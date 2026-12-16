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
    private const string IconRoot = "/UI/UMGAssets/Icons/Customization/";
    private readonly DefaultFileProvider provider;
    private readonly ConcurrentDictionary<string, byte[]> iconCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly object providerLock = new();
    public List<Character> Characters { get; } = [];
    public List<Skin> Items { get; } = [];
    public int MountedFiles => provider.Files.Count;
    public DefaultFileProvider Provider => provider;
    public object ProviderLock => providerLock;

    public CatalogService(AppConfig cfg)
    {
        if (string.IsNullOrWhiteSpace(cfg.AesKey)) throw new InvalidOperationException("Missing AES key. Enter your Dead by Daylight AES key in Settings.");
        provider = Program.CreateProvider(cfg, out _, out _);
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
            var match = Regex.Match(id, @"(?:^|_)(head|torso|legs|body|weapon|outfit|mask|arms|w(?=\d))(?=\d|_|$)", RegexOptions.IgnoreCase);
            if (!match.Success) continue;
            var category = match.Groups[1].Value.ToLowerInvariant() switch { "head" or "mask" => "Head", "torso" => "Torso", "legs" => "Legs", "body" => "Body", "weapon" or "w" => "Weapon", "outfit" => "Outfit", _ => "Other" };
            var skin = new Skin(id, character.Code, category, path);
            var key = character.Code + ":" + id;
            if (!dict.TryGetValue(key, out var old) || (rel.Contains('/') && !old.IconPath[(old.IconPath.IndexOf(IconRoot, StringComparison.OrdinalIgnoreCase) + IconRoot.Length)..].Contains('/'))) dict[key] = skin;
        }
        Items.AddRange(dict.Values.OrderBy(i => i.Id, StringComparer.OrdinalIgnoreCase));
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
        var character = Characters.First(c => c.Code == item.CharacterCode);
        var m = Regex.Match(item.Id, @"^[^_]+_(head|torso|legs|weapon|body|outfit|mask|arms|w)_?(\d+)(.*)$", RegexOptions.IgnoreCase);
        if (!m.Success) return new(item.Id,character.Code,character.Name,item.Category,item.IconPath,"fallback",[],[],[],[],false,$"{item.Id}\nNo matching model found.");
        var slot = m.Groups[1].Value;
        var digits = m.Groups[2].Value;
        var variant = m.Groups[3].Value;
        var prefixes = character.Prefixes.Concat(Items.Where(i => i.CharacterCode == character.Code).Select(i => i.Id.Split('_')[0])).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var paths = provider.Files.Keys.Where(p => p.EndsWith(".uasset",StringComparison.OrdinalIgnoreCase) && (p.Contains($"/DBDCharacters/{character.Code}/",StringComparison.OrdinalIgnoreCase) || p.Contains($"/{character.Code}/",StringComparison.OrdinalIgnoreCase) || p.Contains("/Content/Characters/",StringComparison.OrdinalIgnoreCase))).ToArray();
        var slots = slot.ToLowerInvariant() switch
        {
            "outfit" when character.Role == "Killer" => new[] {"Head","Mask","Body","Torso","Legs","Weapon","W"},
            "outfit" => new[] {"Head","Torso","Legs"},
            "w" or "weapon" => new[] {"Weapon","W"},
            _ => new[] {slot}
        };
        (List<string> meshes, List<string> materials) Find(IEnumerable<string> candidates, bool exact)
        {
            var meshes = new List<string>(); var materials = new List<string>();
            foreach (var path in candidates)
            {
                var name = Path.GetFileNameWithoutExtension(path);
                bool mesh = name.StartsWith("SKM_",StringComparison.OrdinalIgnoreCase) || name.StartsWith("SM_",StringComparison.OrdinalIgnoreCase);
                bool material = name.StartsWith("MI_",StringComparison.OrdinalIgnoreCase);
                if (!mesh && !material) continue;
                if (!prefixes.Any(p => Regex.IsMatch(name, @"(?:^|_)" + Regex.Escape(p) + @"(?=_|[A-Z])", RegexOptions.IgnoreCase))) continue;
                bool match = slots.Any(s => {
                    var n = Regex.Match(name, Regex.Escape(s) + @"(?:_?ACC)?[A-Za-z]?_?(\d+)(.*)$",RegexOptions.IgnoreCase);
                    if (!n.Success) return false;
                    var same = exact ? n.Groups[1].Value == digits : long.TryParse(n.Groups[1].Value,out var a) && long.TryParse(digits,out var b) && a == b;
                    if (!same) return false;
                    var suffix = n.Groups[2].Value;
                    return mesh ? suffix.Length == 0 || Regex.IsMatch(suffix, @"^[A-Za-z]$") || suffix.Equals(variant,StringComparison.OrdinalIgnoreCase) : suffix.Equals(variant,StringComparison.OrdinalIgnoreCase) || (variant.Length > 0 && suffix.StartsWith(variant + "_",StringComparison.OrdinalIgnoreCase));
                });
                if (match) (mesh ? meshes : materials).Add(path);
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
            matchMode = "fallback";
        }
        bool baseHeadIncluded = false;
        if ((slot.Equals("head",StringComparison.OrdinalIgnoreCase) || slot.Equals("outfit",StringComparison.OrdinalIgnoreCase)) && meshes.Any(path => Path.GetFileNameWithoutExtension(path).Contains("_Head", StringComparison.OrdinalIgnoreCase))
            && !meshes.Any(path => Regex.IsMatch(Path.GetFileNameWithoutExtension(path), @"^SKM_.+_Head_?\d+", RegexOptions.IgnoreCase)))
        {
            var baseHeads = paths.Where(p => (p.Contains($"/DBDCharacters/{character.Code}/",StringComparison.OrdinalIgnoreCase) || p.Contains("/Content/Characters/",StringComparison.OrdinalIgnoreCase)) && prefixes.Any(prefix => Path.GetFileNameWithoutExtension(p).Equals($"SKM_{prefix}_Head00",StringComparison.OrdinalIgnoreCase) || Path.GetFileNameWithoutExtension(p).Equals($"SKM_{prefix}_Head000",StringComparison.OrdinalIgnoreCase))).ToList();
            if (baseHeads.Count == 0) baseHeads = paths.Where(p => p.Contains($"/DBDCharacters/{character.Code}/",StringComparison.OrdinalIgnoreCase) && p.Contains("/Heads/",StringComparison.OrdinalIgnoreCase) && Regex.IsMatch(Path.GetFileNameWithoutExtension(p), @"^SKM_.+_Head00(?:0)?$",RegexOptions.IgnoreCase)).ToList();
            foreach (var head in baseHeads) if (!meshes.Contains(head,StringComparer.OrdinalIgnoreCase)) meshes.Add(head);
            baseHeadIncluded = baseHeads.Count > 0;
        }
        var overrides = new List<MaterialOverride>();
        var missing = new List<string>();
        string? AssetPath(string objectPath)
        {
            var asset = objectPath.Split('.')[0];
            if (asset.StartsWith("/Game/", StringComparison.OrdinalIgnoreCase))
                return "DeadByDaylight/Content/" + asset[6..] + ".uasset";
            var parts = asset.TrimStart('/').Split('/', 2);
            if (parts.Length != 2) return null;
            var suffix = "/" + parts[0] + "/Content/" + parts[1] + ".uasset";
            return provider.Files.Keys.FirstOrDefault(p => p.StartsWith("DeadByDaylight/Plugins/", StringComparison.OrdinalIgnoreCase) && p.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
        }
        string? FindMaterial(string stem, bool baseHead, string meshPath)
        {
            var names = new List<string> { stem + variant };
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
                    var mesh = provider.LoadPackage(meshPath).GetExports().FirstOrDefault(x => x is USkeletalMesh or UStaticMesh) ?? throw new InvalidOperationException("Mesh not found");
                    var data = JObject.FromObject(mesh);
                    var meshSlots = (data["SkeletalMaterials"] ?? data["StaticMaterials"]) as JArray ?? new JArray();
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
                        var isBaseHead = Regex.IsMatch(Path.GetFileNameWithoutExtension(meshPath), @"^SKM_.*_Head0{2,3}$", RegexOptions.IgnoreCase);
                        string? replacement = null;
                        if (!shared && variant.Length > 0)
                        {
                            replacement = FindMaterial(stem, false, meshPath);
                            // Only a separate base head may inherit the selected head number. Torso00 can be skin.
                            if (replacement == null && isBaseHead && Regex.IsMatch(stem, @"0{2,3}$")) replacement = FindMaterial(stem, true, meshPath);
                            if (replacement == null) missing.Add($"{item.Id}: no {variant} material for {defaultName} on {Path.GetFileNameWithoutExtension(meshPath)}");
                        }
                        else if (!shared && variant.Length == 0 && isBaseHead && Regex.IsMatch(stem, @"0{2,3}$")) replacement = FindMaterial(stem, true, meshPath);
                        if (replacement != null && !materials.Contains(replacement, StringComparer.OrdinalIgnoreCase)) materials.Add(replacement);
                        overrides.Add(new(meshPath, exportedSlotIndex, slotName, defaultPath, replacement));
                    }
                    if (slotIndex == 0) missing.Add($"{item.Id}: no material slots on {Path.GetFileNameWithoutExtension(meshPath)}");
                }
                catch (Exception ex) { missing.Add($"{item.Id}: cannot read material slots on {Path.GetFileNameWithoutExtension(meshPath)}: {ex.Message}"); }
            }
        }
        meshes.Sort(StringComparer.OrdinalIgnoreCase); materials.Sort(StringComparer.OrdinalIgnoreCase);
        var text = item.Id + "\n" + string.Join("\n",meshes.Concat(materials));
        return new(item.Id,character.Code,character.Name,item.Category,item.IconPath,matchMode,meshes,materials,overrides,missing,baseHeadIncluded,text);
    }
    public void Dispose() => provider.Dispose();
}
