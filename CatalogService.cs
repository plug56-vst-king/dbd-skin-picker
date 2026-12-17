using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using CUE4Parse.FileProvider;
using CUE4Parse.UE4.Assets.Exports.Texture;
using CUE4Parse.UE4.Assets.Exports.SkeletalMesh;
using CUE4Parse.UE4.Assets.Exports.StaticMesh;
using CUE4Parse_Conversion.Textures;
using CUE4Parse_Conversion.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SkiaSharp;

namespace DbdExtract;

internal record Character(string Code, string Name, string Role, string? PortraitIconPath, List<string> Prefixes);
internal record Skin(string Id, string CharacterCode, string Category, string IconPath);
internal record MaterialOverride(string Mesh, int SlotIndex, string SlotName, string DefaultMaterial, string? OverrideMaterial);
internal record Resolved(string ItemId, string CharacterCode, string CharacterName, string Category, string IconPath, string MatchMode, List<string> Meshes, List<string> Materials, List<MaterialOverride> MaterialOverrides, List<string> MissingMaterialSlots, bool BaseHeadIncluded, string CopyText);

internal sealed class CatalogService : IDisposable
{
    readonly SkinTables tables;
    readonly ConcurrentDictionary<string,string[]> pathCache = new();
    readonly HashSet<string> tinyMeshes = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string,JArray> slotCache = new(StringComparer.OrdinalIgnoreCase);
    private const string IconRoot = "/UI/UMGAssets/Icons/Customization/";
    private readonly DefaultFileProvider provider;
    private readonly ConcurrentDictionary<string, byte[]> iconCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly object providerLock = new();
    public List<Character> Characters { get; } = [];
    public List<Skin> Items { get; } = [];
    public int MountedFiles => provider.Files.Count;
    public DefaultFileProvider Provider => provider;
    public object ProviderLock => providerLock;

    public CatalogService(AppConfig cfg, Action<string, int?>? reportProgress = null)
    {
        if (string.IsNullOrWhiteSpace(cfg.AesKey)) throw new InvalidOperationException("Missing AES key. Enter your Dead by Daylight AES key in Settings.");
        reportProgress?.Invoke("paks", null);
        provider = Program.CreateProvider(cfg, out _, out _);
        reportProgress?.Invoke("characters", null);
        foreach (var path in provider.Files.Keys.Where(p => p.EndsWith("/CharacterDescriptionDB.uasset", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                var exports = provider.LoadPackage(path).GetExports().ToList();
                var arr = JArray.Parse(JsonConvert.SerializeObject(exports));
                foreach (var row in arr.SelectMany(x => (x["Rows"] as JObject)?.Properties().Select(p => p.Value) ?? []))
                {
                    var codename = (string?)row["CharacterCodename"];
                    var pathCode = Regex.Match(path, @"/DBDCharacters/([SK]\d{2})/", RegexOptions.IgnoreCase);
                    var code = pathCode.Success ? pathCode.Groups[1].Value.ToUpperInvariant() : codename;
                    if (!pathCode.Success && (string?)row["Role"] == "EPlayerRole::VE_Slasher" && (int?)row["characterIndex"] == 268435456) code = "K01";
                    var roleText = (string?)row["Role"] ?? "";
                    if (string.IsNullOrWhiteSpace(code) || (!roleText.Contains("Camper") && !roleText.Contains("Slasher"))) continue;
                    if (Characters.Any(c => c.Code.Equals(code, StringComparison.OrdinalIgnoreCase))) continue;
                    var name = (string?)row["DebugName"] ?? "";
                    name = Regex.Replace(name, @"^\[[^]]+\]\s*", "").Trim();
                    if (name.Length == 0) name = (string?)row["DisplayName"]?["LocalizedString"] ?? code;
                    var prefixes = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { code };
                    if (Regex.IsMatch(code, @"^[SK]\d{2}$", RegexOptions.IgnoreCase)) prefixes.Add(code[..1] + "0" + code[1..]);
                    if (!string.IsNullOrWhiteSpace(codename)) prefixes.Add(codename);
                    var first = name.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
                    if (!string.IsNullOrWhiteSpace(first)) prefixes.Add(first);
                    foreach (var v in row["CustomizationDescription"] ?? new JArray())
                    {
                        var id = (string?)v["DefaultItemId"]?["RowValue"];
                        if (id?.Contains('_') == true) prefixes.Add(id.Split('_')[0]);
                    }
                    var portrait = (string?)row["HudIcon"]?["ObjectPath"];
                    if (portrait?.StartsWith("/Game/", StringComparison.OrdinalIgnoreCase) == true)
                    {
                        portrait = "DeadByDaylight/Content/" + portrait[6..].Split('.')[0] + ".uasset";
                        if (!provider.Files.ContainsKey(portrait)) portrait = null;
                    }
                    else portrait = null;
                    Characters.Add(new(code, name, roleText.Contains("Camper") ? "Survivor" : "Killer", portrait, prefixes.ToList()));
                }
            }
            catch (Exception e) { Console.Error.WriteLine($"Character table {path}: {e.Message}"); }
        }
        if (Characters.Count == 0) { provider.Dispose(); throw new InvalidOperationException("No characters found. Check Paks folder, AES key, and .usmap mapping."); }
        reportProgress?.Invoke("index", null);
        Characters.Sort((a,b) => string.Compare(a.Name,b.Name,StringComparison.OrdinalIgnoreCase));
        var dict = new Dictionary<string, Skin>(StringComparer.OrdinalIgnoreCase);
        var iconPaths = provider.Files.Keys.Where(p => p.Contains(IconRoot, StringComparison.OrdinalIgnoreCase) && p.EndsWith(".uasset", StringComparison.OrdinalIgnoreCase)).ToArray();
        Character? NumericCharacter(string prefix)
        {
            var m = Regex.Match(prefix, @"^([SK])(\d{2,3})$", RegexOptions.IgnoreCase);
            if (!m.Success || !int.TryParse(m.Groups[2].Value, out var n)) return null;
            var code = m.Groups[1].Value.ToUpperInvariant() + n.ToString("D2");
            return Characters.FirstOrDefault(c => c.Code.Equals(code, StringComparison.OrdinalIgnoreCase));
        }
        var folderOwners = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in iconPaths)
        {
            var rel = path[(path.IndexOf(IconRoot, StringComparison.OrdinalIgnoreCase) + IconRoot.Length)..];
            var parts = rel.Split('/');
            if (parts.Length < 2) continue;
            var prefix = Path.GetFileNameWithoutExtension(rel).Split('_')[0];
            var owners = Characters.Where(c => c.Prefixes.Contains(prefix, StringComparer.OrdinalIgnoreCase)).ToList();
            var owner = NumericCharacter(prefix) ?? (owners.Count == 1 ? owners[0] : null);
            if (owner == null || (parts[0].Equals("Trapper", StringComparison.OrdinalIgnoreCase) && prefix.Equals("S01", StringComparison.OrdinalIgnoreCase))) continue;
            if (!folderOwners.TryGetValue(parts[0], out var codes)) folderOwners[parts[0]] = codes = new(StringComparer.OrdinalIgnoreCase);
            codes.Add(owner.Code);
        }
        foreach (var path in iconPaths)
        {
            var rel = path[(path.IndexOf(IconRoot, StringComparison.OrdinalIgnoreCase) + IconRoot.Length)..];
            if (Regex.IsMatch(rel, @"charm|playercard|badge|banner|portrait|tome", RegexOptions.IgnoreCase)) continue;
            var id = Path.GetFileNameWithoutExtension(rel);
            var segments = rel.Split('/');
            var prefix = id.Split('_')[0];
            var byFolder = segments.Length > 1 ? Characters.Where(c => c.Prefixes.Contains(segments[0], StringComparer.OrdinalIgnoreCase)).ToList() : [];
            var byPrefix = Characters.Where(c => c.Prefixes.Contains(prefix, StringComparer.OrdinalIgnoreCase)).ToList();
            var pluginCode = Regex.Match(path, @"/(?:DBDCustomization/(?:Killers|Survivors)|DBDCharacters)/([SK]\d{2,3})/", RegexOptions.IgnoreCase);
            Character? character = null;
            if (pluginCode.Success)
            {
                var code = pluginCode.Groups[1].Value;
                character = Characters.FirstOrDefault(c => c.Code.Equals(code, StringComparison.OrdinalIgnoreCase));
                if (character == null && int.TryParse(code[1..], out var number))
                    character = Characters.FirstOrDefault(c => c.Code.Equals(code[..1] + number.ToString("D2"), StringComparison.OrdinalIgnoreCase));
            }
            var sharedFolder = segments.Length > 1 && folderOwners.TryGetValue(segments[0], out var ownersInFolder) && ownersInFolder.Count > 1;
            character ??= sharedFolder ? NumericCharacter(prefix) ?? (byPrefix.Count == 1 ? byPrefix[0] : null)
                : byFolder.Count == 1 ? byFolder[0] : byPrefix.Count == 1 ? byPrefix[0] : null;
            if (character == null) continue;
            var match = Regex.Match(id, @"(?:^|_)(head|torso|legs|body|weapon|outfit|mask|hair|arms|w(?=\d))(?=\d|_|$)", RegexOptions.IgnoreCase);
            if (!match.Success) continue;
            var category = match.Groups[1].Value.ToLowerInvariant() switch { "head" or "mask" or "hair" => "Head", "torso" => "Torso", "legs" => "Legs", "body" => "Body", "weapon" or "w" => "Weapon", "outfit" => "Outfit", _ => "Other" };
            var skin = new Skin(id, character.Code, category, path);
            var key = character.Code + ":" + id;
            if (!dict.TryGetValue(key, out var old) || (rel.Contains('/') && !old.IconPath[(old.IconPath.IndexOf(IconRoot, StringComparison.OrdinalIgnoreCase) + IconRoot.Length)..].Contains('/'))) dict[key] = skin;
        }
        Items.AddRange(dict.Values.OrderBy(i => i.Id, StringComparer.OrdinalIgnoreCase));
        tables = new(provider,Items,reportProgress);
    }
    public byte[] RenderIconPng(string path)
    {
        if (!Items.Any(i => i.IconPath.Equals(path, StringComparison.OrdinalIgnoreCase)) && !Characters.Any(c => string.Equals(c.PortraitIconPath, path, StringComparison.OrdinalIgnoreCase))) throw new FileNotFoundException("Unknown icon");
        return iconCache.GetOrAdd(path, p => { lock (providerLock) { var texture = provider.LoadPackage(p).GetExports().OfType<UTexture2D>().FirstOrDefault() ?? throw new InvalidOperationException("Texture not found"); var options = new ExportOptions(texturePlatform: ETexturePlatform.DesktopMobile, textureFormat: ETextureFormat.Png); var bitmap = texture.Decode(options) ?? throw new InvalidOperationException("Texture decode failed"); return bitmap.Encode(options, out _); } });
    }
    public Resolved Resolve(string id)
    {
        var parts = id.Split(':', 2);
        var candidates = Items.Where(i => i.Id.Equals(parts[^1], StringComparison.OrdinalIgnoreCase)
            && (parts.Length == 1 || i.CharacterCode.Equals(parts[0], StringComparison.OrdinalIgnoreCase))).ToArray();
        if (candidates.Length > 1) throw new ArgumentException($"Ambiguous item {id}. Use characterCode:itemId.");
        var item = candidates.SingleOrDefault() ?? throw new KeyNotFoundException($"Unknown item: {id}");
        return ResolveItem(item);
    }
    private Resolved ResolveItem(Skin item)
    {
        var character = Characters.First(c => c.Code == item.CharacterCode);
        var extras = tables.Attachments(item.CharacterCode,item.Id);
        var direct = tables.Mesh(item.CharacterCode,item.Id);
        var proxyOnly = direct==null && tables.Proxy(item.CharacterCode,item.Id) && extras.Length>0;
        if (proxyOnly) direct = extras[0];
        if (item.Category=="Outfit" && tables.Parts(item.CharacterCode,item.Id) is { } ids &&
            ids.All(k=>tables.Mesh(character.Code,k)!=null || tables.Attachments(character.Code,k).Length>0))
        {
            var pieces = ids.Select(k=>{
                var known = Items.FirstOrDefault(i=>i.CharacterCode.Equals(character.Code,StringComparison.OrdinalIgnoreCase) && i.Id.Equals(k,StringComparison.OrdinalIgnoreCase));
                return ResolveItem(known ?? new Skin(k,character.Code,"Other",""));
            }).ToArray();
            if (pieces.All(r=>r.MatchMode is "item-db" or "blueprint"))
            {
                var models = pieces.SelectMany(r=>r.Meshes).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                var mats = pieces.SelectMany(r=>r.Materials).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                return new(item.Id,character.Code,character.Name,item.Category,item.IconPath,"outfit-db",models,mats,
                    pieces.SelectMany(r=>r.MaterialOverrides).Distinct().ToList(),pieces.SelectMany(r=>r.MissingMaterialSlots).ToList(),
                    pieces.Any(r=>r.BaseHeadIncluded),item.Id+"\n"+string.Join("\n",models.Concat(mats)));
            }
        }
        (string Slot, string Digits, string Variant, string[]? Tokens)? Special(string id)
        {
            var cv = Regex.Match(id, @"^[^_]+_outfit_CV(0[1-4])$", RegexOptions.IgnoreCase);
            if (cv.Success) return ("outfit", "01", "_CV" + cv.Groups[1].Value, ["CV" + cv.Groups[1].Value]);
            if (id.Equals("MT_Mask_DG_01", StringComparison.OrdinalIgnoreCase)) return ("head", "01", "_DG_01", ["DG01", "DG_01"]);
            if (id.Equals("TN_Body_Peng", StringComparison.OrdinalIgnoreCase)) return ("body", "01", "_Peng", ["Peng", "PENG", "PengSwift"]);
            if (id.Equals("Wraith_Body_Ohmwrecker", StringComparison.OrdinalIgnoreCase)) return ("body", "01", "_Ohmwrecker", ["OhmWrecker"]);
            if (id.Equals("TN_Head_TheSwiftLegend", StringComparison.OrdinalIgnoreCase)) return ("head", "01", "_TheSwiftLegend", ["Swift"]);
            if (id.Equals("TW_Head_Marth88", StringComparison.OrdinalIgnoreCase)) return ("head", "01", "_Marth88", ["Marth88"]);
            return null;
        }
        string Norm(string value) => value.Replace("_", "").ToLowerInvariant();
        bool MatchesSlotPart(string part, string s, bool material)
        {
            if (part.Equals(s, StringComparison.OrdinalIgnoreCase)) return true;
            if (!part.StartsWith(s, StringComparison.OrdinalIgnoreCase)) return false;
            var remainder = part[s.Length..];
            if (remainder.Length == 0) return true;
            if (remainder[0] == '_' || char.IsUpper(remainder[0])) return true;
            return material && remainder.Equals("s", StringComparison.OrdinalIgnoreCase);
        }
        bool MeshSlotMatches(string part, string s) => MatchesSlotPart(part, s, false)
            || (s.Equals("head", StringComparison.OrdinalIgnoreCase) && part.Equals("HAcc", StringComparison.OrdinalIgnoreCase))
            || (s.Equals("torso", StringComparison.OrdinalIgnoreCase) && part.Equals("TAcc", StringComparison.OrdinalIgnoreCase))
            || (s.Equals("legs", StringComparison.OrdinalIgnoreCase) && part.Equals("LAcc", StringComparison.OrdinalIgnoreCase));
        bool IsCharPath(string path) => path.Contains($"/{character.Code}/", StringComparison.OrdinalIgnoreCase);
        bool IsBareVfMesh(string path, string name) => path.Contains("/Models/", StringComparison.OrdinalIgnoreCase)
            && Regex.IsMatch(name, @"^[SK]0?\d{2,3}_V\d+_\d+(?:_[A-Za-z0-9]+)?_(?:Head|HAcc|Torso|TAcc|Legs|LAcc|Body|Weapon|W)$", RegexOptions.IgnoreCase);
        var special = Special(item.Id);
        var specialModelTokenOnly = item.Id.Equals("MT_Mask_DG_01", StringComparison.OrdinalIgnoreCase);
        string slot, digits, variant;
        string[]? specialTokens = null;
        if (special != null)
        {
            slot = special.Value.Slot; digits = special.Value.Digits; variant = special.Value.Variant; specialTokens = special.Value.Tokens;
        }
        else
        {
            var m = Regex.Match(item.Id, @"^[^_]+_(head|torso|legs|weapon|body|outfit|mask|hair|arms|w)_?(\d+)(.*)$", RegexOptions.IgnoreCase);
            if (!m.Success && direct==null) return new(item.Id,character.Code,character.Name,item.Category,item.IconPath,"fallback",[],[],[],[],false,$"{item.Id}\nNo matching mesh found.");
            slot = m.Success ? m.Groups[1].Value : item.Category;
            digits = m.Groups[2].Value;
            variant = m.Groups[3].Value;
        }
        var prefixes = character.Prefixes.Concat(Items.Where(i => i.CharacterCode == character.Code).Select(i => i.Id.Split('_')[0])).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var paths = pathCache.GetOrAdd(character.Code, _=>provider.Files.Keys.Where(p => p.EndsWith(".uasset",StringComparison.OrdinalIgnoreCase) && (p.Contains($"/DBDCharacters/{character.Code}/",StringComparison.OrdinalIgnoreCase) || p.Contains($"/{character.Code}/",StringComparison.OrdinalIgnoreCase) || p.Contains("/Content/Characters/",StringComparison.OrdinalIgnoreCase))).ToArray());
        var slots = slot.ToLowerInvariant() switch
        {
            "outfit" when character.Role == "Killer" => new[] {"Head","Mask","Body","Torso","Legs","Weapon","W"},
            "outfit" => new[] {"Head","Torso","Legs"},
            "w" or "weapon" => new[] {"Weapon","W"},
            _ => new[] {slot}
        };
        // Older character meshes have no SKM_ prefix. Ignore props, rigs and animation references.
        string? ReferenceName(string path, string name)
        {
            if (!path.Contains("/Models/", StringComparison.OrdinalIgnoreCase) ||
                !(IsCharPath(path) || (character.Code == "K01" && path.Contains("/Characters/Slashers/Trapper/", StringComparison.OrdinalIgnoreCase))))
                return null;
            var m = Regex.Match(name, @"^(?:SKM_)?([A-Za-z0-9]+?)_?(Head|Mask|Body|Torso|Legs|Weapon|W|Claw|Hands|Hair)_?(\d+)(_\d+|_P\d+)?_REF$", RegexOptions.IgnoreCase);
            if (!m.Success || !prefixes.Contains(m.Groups[1].Value, StringComparer.OrdinalIgnoreCase)) return null;
            var part = (character.Code, m.Groups[2].Value.ToLowerInvariant()) switch
            {
                ("K05", "hair") => "Head",
                ("K05", "claw") or ("K17", "hands") => "W",
                _ => m.Groups[2].Value
            };
            return $"{m.Groups[1].Value}_{part}{m.Groups[3].Value}{m.Groups[4].Value}";
        }
        (List<string> meshes, List<string> materials) Find(IEnumerable<string> candidates, bool exact, bool numericSuffix = false)
        {
            var meshes = new List<string>(); var materials = new List<string>();
            foreach (var path in candidates)
            {
                var name = Path.GetFileNameWithoutExtension(path);
                bool reference = name.EndsWith("_REF", StringComparison.OrdinalIgnoreCase);
                if (reference)
                {
                    var normalized = ReferenceName(path, name);
                    if (normalized == null) continue;
                    name = normalized;
                }
                bool mesh = reference || name.StartsWith("SKM_",StringComparison.OrdinalIgnoreCase) || name.StartsWith("SM_",StringComparison.OrdinalIgnoreCase) || IsBareVfMesh(path, name);
                bool material = name.StartsWith("MI_",StringComparison.OrdinalIgnoreCase);
                if (!mesh && !material) continue;
                if (mesh && path.Contains("/Effects/Meshes/", StringComparison.OrdinalIgnoreCase)) continue;
                // A filename hit on a static prop must not supplement a table-linked mesh.
                // Explicit Blueprint attachments are resolved separately.
                if (mesh && direct!=null && !path.Equals(direct,StringComparison.OrdinalIgnoreCase)
                    && (name.StartsWith("SM_",StringComparison.OrdinalIgnoreCase)
                        || path.Contains("/Static/",StringComparison.OrdinalIgnoreCase))) continue;
                if (mesh && name.StartsWith("SM_", StringComparison.OrdinalIgnoreCase) && Regex.IsMatch(name, @"_V\d+_\d+_")
                    && paths.Any(p => Path.GetFileNameWithoutExtension(p).Equals("SKM_" + name[3..], StringComparison.OrdinalIgnoreCase))) continue;
                if (mesh && specialModelTokenOnly && !specialTokens!.Any(t => Norm(name).Contains(Norm(t)))) continue;
                if (!prefixes.Any(p => Regex.IsMatch(name, @"(?:^|_)" + Regex.Escape(p) + @"(?=_|[A-Z])", RegexOptions.IgnoreCase))) continue;
                bool match = false;
                if (slots.Any(s => {
                    var n = Regex.Match(name, Regex.Escape(s) + @"(?:_?ACC)?[A-Za-z]?_?(\d+)(.*)$",RegexOptions.IgnoreCase);
                    if (!n.Success) return false;
                    var same = exact ? n.Groups[1].Value == digits : long.TryParse(n.Groups[1].Value,out var a) && long.TryParse(digits,out var b) && a == b;
                    if (!same) return false;
                    var suffix = n.Groups[2].Value;
                    if (mesh) return suffix.Length == 0 || Regex.IsMatch(suffix, @"^[A-Za-z]$") || suffix.Equals(variant,StringComparison.OrdinalIgnoreCase)
                        || (numericSuffix && variant.Length == 0 && Regex.IsMatch(suffix, @"^_\d+$"))
                        || specialTokens?.Any(t => Norm(suffix) == Norm(t)) == true;
                    return suffix.Equals(variant,StringComparison.OrdinalIgnoreCase) || (variant.Length > 0 && suffix.StartsWith(variant + "_",StringComparison.OrdinalIgnoreCase))
                        || specialTokens?.Any(t => Norm(suffix) == Norm(t) || Norm(suffix).StartsWith(Norm(t))) == true;
                })) match = true;
                if (!match && (mesh || material))
                {
                    var vf = Regex.Match(name, @"^(?:SKM_|SM_)?([A-Za-z0-9]+)(?:_V\d+)?_(\d+)(?:_([A-Za-z0-9]+))?_([A-Za-z][A-Za-z0-9]*)$", RegexOptions.IgnoreCase);
                    if (mesh && vf.Success && long.TryParse(vf.Groups[2].Value, out var va) && long.TryParse(digits, out var vb) && va == vb
                        && slots.Any(s => MeshSlotMatches(vf.Groups[4].Value, s))
                        && (!vf.Groups[3].Success || (variant.Length > 0 && (Norm(vf.Groups[3].Value) == Norm(variant) || specialTokens?.Any(t => Norm(t) == Norm(vf.Groups[3].Value)) == true))))
                        match = true;
                    var vfm = Regex.Match(name, @"^MI_([A-Za-z0-9]+)_V\d+_(\d+)_(.+)$", RegexOptions.IgnoreCase);
                    if (material && vfm.Success && long.TryParse(vfm.Groups[2].Value, out var ma) && long.TryParse(digits, out var mb) && ma == mb)
                    {
                        var tail = vfm.Groups[3].Value;
                        var matVar = ""; var slotPart = tail;
                        var tv = Regex.Match(tail, @"^((?:0[1-9]|CV\d+|P\d+))_(.+)$", RegexOptions.IgnoreCase);
                        if (tv.Success) { matVar = tv.Groups[1].Value; slotPart = tv.Groups[2].Value; }
                        var reqVar = variant.TrimStart('_');
                        bool varOk = reqVar.Length == 0 ? matVar.Length == 0 : matVar.Equals(reqVar, StringComparison.OrdinalIgnoreCase);
                        if (varOk && slots.Any(s => MatchesSlotPart(slotPart, s, true))) match = true;
                    }
                }
                if (!match && mesh && specialTokens != null && IsCharPath(path) && specialTokens.Any(t => Norm(name).Contains(Norm(t)))) match = true;
                if (match) (mesh ? meshes : materials).Add(path);
            }
            // A dedicated variant replaces only its own base mesh, never another outfit part.
            if (variant.Length > 0)
            {
                var suffix = variant + "_REF.uasset";
                foreach (var path in meshes.Where(p => p.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)).ToArray())
                {
                    var key = Norm(Path.GetFileName(path)[..^suffix.Length] + "_REF.uasset");
                    meshes.RemoveAll(p => Norm(Path.GetFileName(p)) == key);
                }
            }
            return (meshes,materials);
        }
        var pluginFolder = Regex.Match(item.IconPath, @"^(.*?/DBDCustomization/(?:Killers|Survivors)/[SK]\d{2,3}/[^/]+/)", RegexOptions.IgnoreCase);
        var localPaths = pluginFolder.Success ? paths.Where(p => p.StartsWith(pluginFolder.Groups[1].Value, StringComparison.OrdinalIgnoreCase)).ToArray() : [];
        var (meshes,materials) = Find(localPaths, true);
        if (meshes.Count == 0) (meshes,materials) = Find(paths, true);
        var matchMode = "exact";
        if (meshes.Count == 0)
        {
            (meshes,materials) = Find(localPaths, false);
            if (meshes.Count == 0) (meshes,materials) = Find(paths, false);
            if (meshes.Count == 0)
            {
                (meshes,materials) = Find(localPaths, false, true);
                if (meshes.Count == 0) (meshes,materials) = Find(paths, false, true);
            }
            matchMode = "fallback";
            if (direct==null && meshes.Count == 0 && localPaths.Length > 0)
            {
                var folderDigits = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var p in localPaths)
                {
                    var n = Path.GetFileNameWithoutExtension(p);
                    bool meshAsset = n.StartsWith("SKM_", StringComparison.OrdinalIgnoreCase) || n.StartsWith("SM_", StringComparison.OrdinalIgnoreCase) || IsBareVfMesh(p, n);
                    if (!meshAsset || n.EndsWith("_REF", StringComparison.OrdinalIgnoreCase)) continue;
                    if (!prefixes.Any(pre => Regex.IsMatch(n, @"(?:^|_)" + Regex.Escape(pre) + @"(?=_|[A-Z])", RegexOptions.IgnoreCase))) continue;
                    var dm = Regex.Match(n, @"_V\d+_(\d+)(?:_[A-Za-z0-9]+)?_(?:Head|HAcc|Torso|TAcc|Legs|LAcc|Body|Weapon|W)$", RegexOptions.IgnoreCase);
                    if (dm.Success) folderDigits.Add(dm.Groups[1].Value);
                }
                if (folderDigits.Count == 1 && !folderDigits.Contains(digits))
                {
                    digits = folderDigits.Single();
                    (meshes,materials) = Find(localPaths, true);
                    if (meshes.Count == 0) (meshes,materials) = Find(localPaths, false);
                }
            }
        }
        bool baseHeadIncluded = false;
        if ((slot.Equals("head",StringComparison.OrdinalIgnoreCase) || slot.Equals("outfit",StringComparison.OrdinalIgnoreCase)) && meshes.Any(path => {
                var n = Path.GetFileNameWithoutExtension(path);
                return n.Contains("_Head", StringComparison.OrdinalIgnoreCase) || n.Contains("_HAcc", StringComparison.OrdinalIgnoreCase);
            })
            && !meshes.Any(path => {
                var n = Path.GetFileNameWithoutExtension(path);
                return Regex.IsMatch(n, @"^SKM_.+_Head_?\d+|_Head\d+_REF$", RegexOptions.IgnoreCase) || Regex.IsMatch(n, @"^(?:SKM_)?[A-Za-z0-9]+(?:_V\d+)?_\d+(?:_[A-Za-z0-9]+)?_Head$", RegexOptions.IgnoreCase);
            }))
        {
            var baseHeads = paths.Where(p => (p.Contains($"/DBDCharacters/{character.Code}/",StringComparison.OrdinalIgnoreCase) || p.Contains("/Content/Characters/",StringComparison.OrdinalIgnoreCase)) && prefixes.Any(prefix => Path.GetFileNameWithoutExtension(p).Equals($"SKM_{prefix}_Head00",StringComparison.OrdinalIgnoreCase) || Path.GetFileNameWithoutExtension(p).Equals($"SKM_{prefix}_Head000",StringComparison.OrdinalIgnoreCase))).ToList();
            if (baseHeads.Count == 0) baseHeads = paths.Where(p => p.Contains($"/DBDCharacters/{character.Code}/",StringComparison.OrdinalIgnoreCase) && p.Contains("/Heads/",StringComparison.OrdinalIgnoreCase) && Regex.IsMatch(Path.GetFileNameWithoutExtension(p), @"^SKM_.+_Head00(?:0)?$",RegexOptions.IgnoreCase)).ToList();
            if (baseHeads.Count == 0) baseHeads = paths.Where(p => p.Contains($"/DBDCharacters/{character.Code}/",StringComparison.OrdinalIgnoreCase) && Regex.IsMatch(Path.GetFileNameWithoutExtension(p), @"^SKM_.+_V\d+_00[01]_Head$",RegexOptions.IgnoreCase)).ToList();
            foreach (var head in baseHeads) if (!meshes.Contains(head,StringComparer.OrdinalIgnoreCase)) meshes.Add(head);
            baseHeadIncluded = baseHeads.Count > 0;
        }
        if (direct!=null)
        {
            // A shared face may be the primary mesh. Retain its hair/accessories.
            if (!meshes.Contains(direct,StringComparer.OrdinalIgnoreCase))
            {
                meshes.RemoveAll(path=>!Regex.IsMatch(Path.GetFileNameWithoutExtension(path),@"(?:_|Head|Body|Legs|Torso|Mask)[HTL]?Acc",RegexOptions.IgnoreCase));
                meshes.Add(direct);
                baseHeadIncluded = item.Category=="Head" && meshes.Count>1;
                materials.Clear();
            }
            matchMode = "item-db";
        }
        if (extras.Length>0 && direct!=null)
        {
            // Replace filename guesses with the components explicitly linked by this row.
            meshes = (proxyOnly ? extras : extras.Prepend(direct)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            matchMode = "blueprint";
            baseHeadIncluded = !proxyOnly && item.Category=="Head" && meshes.Count>1;
        }
        var dbBacked = tables.HasRow(item.CharacterCode,item.Id) && matchMode is "item-db" or "blueprint";
        var overrides = new List<MaterialOverride>();
        var missing = new List<string>();
        if (proxyOnly && extras.All(x=>Path.GetFileNameWithoutExtension(x).Contains("ACC",StringComparison.OrdinalIgnoreCase)))
            missing.Add($"{item.Id}: accessory only, check the shared body for the base mesh");
        string? AssetPath(string objectPath)
        {
            var asset = objectPath.Split('.')[0];
            if (asset.StartsWith("/Game/", StringComparison.OrdinalIgnoreCase))
                return "DeadByDaylight/Content/" + asset[6..] + ".uasset";
            return tables.Package(asset);
        }
        string? FindMaterial(string stem, bool baseHead, string meshPath)
        {
            var names = new List<string>();
            void AddName(string value) { if (!string.IsNullOrEmpty(value) && !names.Contains(value, StringComparer.OrdinalIgnoreCase)) names.Add(value); }
            var vfBase = baseHead ? Regex.Match(stem, @"^(MI_.+?_V\d+)_(000|001)_(.+)$", RegexOptions.IgnoreCase) : Match.Empty;
            if (vfBase.Success)
            {
                var root = vfBase.Groups[1].Value;
                var baseNumber = vfBase.Groups[2].Value;
                var tail = vfBase.Groups[3].Value;
                AddName(root + "_" + digits + variant + "_" + tail);
                AddName(root + "_" + baseNumber + "_" + digits + variant + "_" + tail);
                if (long.TryParse(digits, out var number))
                    foreach (var width in new[] { 2, 3 })
                    {
                        var formatted = number.ToString("D" + width);
                        AddName(root + "_" + formatted + variant + "_" + tail);
                        AddName(root + "_" + baseNumber + "_" + formatted + variant + "_" + tail);
                    }
                if (variant.Length > 0)
                {
                    AddName(root + "_" + baseNumber + "_" + digits + "_" + tail);
                    if (long.TryParse(digits, out var outfitNumber))
                        foreach (var width in new[] { 2, 3 })
                            AddName(root + "_" + baseNumber + "_" + outfitNumber.ToString("D" + width) + "_" + tail);
                }
            }
            if (baseHead && Regex.IsMatch(stem, @"0{2,3}$"))
            {
                var root = Regex.Replace(stem, @"0{2,3}$", "");
                names = new List<string> { root + digits + variant };
                if (long.TryParse(digits, out var number))
                    foreach (var width in new[] { 2, 3 })
                    {
                        var name = root + number.ToString("D" + width) + variant;
                        if (!names.Contains(name, StringComparer.OrdinalIgnoreCase)) names.Add(name);
                    }
            }
            else AddName(stem + variant);
            var vfStem = Regex.Match(stem, @"^(MI_.+?_V\d+_\d+)_(.+)$", RegexOptions.IgnoreCase);
            if (vfStem.Success && variant.Length > 0)
            {
                var tail = vfStem.Groups[2].Value;
                var tv = Regex.Match(tail, @"^((?:0[1-9]|CV\d+|P\d+))_(.+)$", RegexOptions.IgnoreCase);
                var slotTail = tv.Success ? tv.Groups[2].Value : tail;
                AddName(vfStem.Groups[1].Value + "_" + variant.TrimStart('_') + "_" + slotTail);
            }
            if (specialTokens != null)
                foreach (var token in specialTokens)
                {
                    AddName(stem + "_" + token);
                    var trailing = Regex.Match(stem, @"^(.*?)(\d+)$");
                    if (trailing.Success) AddName(trailing.Groups[1].Value + token + trailing.Groups[2].Value);
                }
            foreach (var name in names)
            {
                var matches = paths.Where(p => {
                    var n = Path.GetFileNameWithoutExtension(p);
                    return n.Equals(name, StringComparison.OrdinalIgnoreCase) || (variant.Length > 0 && n.StartsWith(name + "_", StringComparison.OrdinalIgnoreCase));
                });
                var ranked = matches.GroupBy(p => (Exact: Path.GetFileNameWithoutExtension(p).Equals(name, StringComparison.OrdinalIgnoreCase),
                    Local: localPaths.Contains(p, StringComparer.OrdinalIgnoreCase),
                    SameDir: Path.GetDirectoryName(p.Replace('/', Path.DirectorySeparatorChar)) == Path.GetDirectoryName(meshPath.Replace('/', Path.DirectorySeparatorChar))))
                    .OrderByDescending(g => g.Key.Exact).ThenByDescending(g => g.Key.Local).ThenByDescending(g => g.Key.SameDir).FirstOrDefault();
                if (ranked == null) continue;
                if (ranked.Count() == 1) return ranked.Single();
                missing.Add($"{item.Id}: ambiguous material {name} on {Path.GetFileNameWithoutExtension(meshPath)}");
                return null;
            }
            return null;
        }
        lock (providerLock)
        {
            foreach (var meshPath in meshes)
            {
                try
                {
                    if (!slotCache.TryGetValue(meshPath,out var meshSlots))
                    {
                        var mesh = provider.LoadPackage(meshPath).GetExports().FirstOrDefault(x => x is USkeletalMesh or UStaticMesh) ?? throw new InvalidOperationException("Mesh not found");
                        if (mesh is USkeletalMesh skeletal && skeletal.LODModels?.FirstOrDefault() is { NumVertices: <= 4 })
                            tinyMeshes.Add(meshPath);
                        var data = JObject.FromObject(mesh);
                        var allSlots = (data["SkeletalMaterials"] ?? data["StaticMaterials"])?.DeepClone() as JArray ?? new JArray();
                        JArray? sections = null;
                        if (data["LODModels"] is JArray lods && lods.Count > 0 && lods[0] is JObject lod)
                            sections = lod["Sections"] as JArray;
                        if (sections is { Count: > 0 })
                        {
                            // PSK exports only sections active in LOD0, so skip unused/disabled material slots too.
                            var active = sections.OfType<JObject>()
                                .Where(s => (bool?)s["bDisabled"] != true)
                                .Select(s => (int?)s["MaterialIndex"])
                                .Where(i => i is >= 0)
                                .Select(i => i!.Value)
                                .ToHashSet();
                            meshSlots = new JArray(allSlots.Where((_, index) => active.Contains(index)));
                        }
                        else meshSlots = allSlots;
                        slotCache.Add(meshPath,meshSlots);
                    }
                    if (tinyMeshes.Contains(meshPath))
                        missing.Add($"{item.Id}: possible placeholder (4 vertices or fewer) on {Path.GetFileNameWithoutExtension(meshPath)}");
                    var slotIndex = 0;
                    for (var i = 0; i < meshSlots.Count; i++)
                    {
                        var entry = meshSlots[i] as JObject;
                        var objectPath = (string?)(entry?["Material"] as JObject)?["ObjectPath"] ?? (string?)(entry?["MaterialInterface"] as JObject)?["ObjectPath"];
                        if (objectPath == null) continue;
                        var exportedSlotIndex = slotIndex++;
                        var defaultPath = AssetPath(objectPath);
                        var slotName = (string?)entry?["MaterialSlotName"] ?? "";
                        if (defaultPath == null)
                        {
                            missing.Add($"{item.Id}: cannot resolve material for slot {exportedSlotIndex} on {Path.GetFileNameWithoutExtension(meshPath)}");
                            overrides.Add(new(meshPath, exportedSlotIndex, slotName, objectPath, null));
                            continue;
                        }
                        var defaultName = Path.GetFileNameWithoutExtension(defaultPath);
                        var shared = defaultPath.Contains("/Content/Characters/Campers/CommonAcc/", StringComparison.OrdinalIgnoreCase) || defaultPath.Contains("/SharedAssets/", StringComparison.OrdinalIgnoreCase) || Regex.IsMatch(defaultName, @"^MI_(?:S?Lashes|.*Eyelashes)", RegexOptions.IgnoreCase);
                        var stem = Regex.Replace(defaultName, @"(?:_TAA\d*|_Inst|_D)+$", "", RegexOptions.IgnoreCase);
                        var meshName = Path.GetFileNameWithoutExtension(meshPath);
                        var isVfBaseHead = Regex.IsMatch(meshName, @"^(?:SKM_)?.*_V\d+_00[01]_Head$", RegexOptions.IgnoreCase);
                        var isBaseHead = isVfBaseHead || Regex.IsMatch(meshName, @"^(?:SKM_)?.*_Head0{2,3}$", RegexOptions.IgnoreCase);
                        var enginePlaceholder = Regex.IsMatch(defaultName, @"^(?:WorldGridMaterial|lambert\d*)$", RegexOptions.IgnoreCase);
                        string? replacement = enginePlaceholder ? null : tables.Replacement(item.CharacterCode,item.Id,defaultPath);
                        // DB rows omit slots that keep the mesh default material; do not guess variants there.
                        var dbDefault = replacement == null && dbBacked && !tables.HasReplacementKey(item.CharacterCode,item.Id, defaultPath);
                        if (replacement==null && !dbDefault && !enginePlaceholder && !shared && variant.Length > 0)
                        {
                            var vfDefault = Regex.Match(defaultName, @"^MI_.+?_V\d+_\d+_((?:0[1-9]|CV\d+|P\d+))_(.+)$", RegexOptions.IgnoreCase);
                            bool alreadyVariant = stem.EndsWith(variant, StringComparison.OrdinalIgnoreCase)
                                || (vfDefault.Success && vfDefault.Groups[1].Value.Equals(variant.TrimStart('_'), StringComparison.OrdinalIgnoreCase))
                                || specialTokens?.Any(t => Norm(defaultName).Contains(Norm(t))) == true;
                            if (alreadyVariant)
                            {
                                if (!materials.Contains(defaultPath, StringComparer.OrdinalIgnoreCase)) materials.Add(defaultPath);
                            }
                            else
                            {
                                if (isVfBaseHead) replacement = FindMaterial(stem, true, meshPath);
                                if (replacement == null) replacement = FindMaterial(stem, false, meshPath);
                                // Only a separate base head may inherit the selected head number. Torso00 can be skin.
                                if (replacement == null && isBaseHead) replacement = FindMaterial(stem, true, meshPath);
                                if (replacement == null) missing.Add($"{item.Id}: no {variant} material for {defaultName} on {Path.GetFileNameWithoutExtension(meshPath)}");
                            }
                        }
                        else if (replacement==null && !dbDefault && !enginePlaceholder && !shared && variant.Length == 0 && isBaseHead) replacement = FindMaterial(stem, true, meshPath);
                        if (replacement != null && !materials.Contains(replacement, StringComparer.OrdinalIgnoreCase)) materials.Add(replacement);
                        else if (replacement == null && !enginePlaceholder && !shared && (variant.Length == 0 || dbDefault) && !materials.Contains(defaultPath, StringComparer.OrdinalIgnoreCase)) materials.Add(defaultPath);
                        overrides.Add(new(meshPath, exportedSlotIndex, slotName, defaultPath, replacement));
                    }
                    if (slotIndex == 0) missing.Add($"{item.Id}: no material slots on {Path.GetFileNameWithoutExtension(meshPath)}");
                }
                catch (Exception ex) { missing.Add($"{item.Id}: cannot read material slots on {Path.GetFileNameWithoutExtension(meshPath)}: {ex.Message}"); }
            }
        }
        meshes.Sort(StringComparer.OrdinalIgnoreCase); materials.Sort(StringComparer.OrdinalIgnoreCase);
        var text = meshes.Count == 0 ? $"{item.Id}\nNo matching mesh found." : item.Id + "\n" + string.Join("\n",meshes.Concat(materials));
        return new(item.Id,character.Code,character.Name,item.Category,item.IconPath,matchMode,meshes,materials,overrides,missing,baseHeadIncluded,text);
    }
    public void Dispose() => provider.Dispose();
}
