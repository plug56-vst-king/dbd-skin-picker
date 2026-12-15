using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using CUE4Parse.FileProvider;
using CUE4Parse.UE4.Assets.Exports.Texture;
using CUE4Parse_Conversion.Textures;
using CUE4Parse_Conversion.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SkiaSharp;

namespace DbdExtract;

internal record Character(string Code, string Name, string Role, string? PortraitIconPath, List<string> Prefixes);
internal record Skin(string Id, string CharacterCode, string Category, string IconPath);
internal record Resolved(string ItemId, string CharacterCode, string CharacterName, string Category, string IconPath, string MatchMode, List<string> Meshes, List<string> Materials, bool BaseHeadIncluded, string CopyText);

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
        foreach (var path in provider.Files.Keys.Where(p => p.Contains(IconRoot, StringComparison.OrdinalIgnoreCase) && p.EndsWith(".uasset", StringComparison.OrdinalIgnoreCase)))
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
            character ??= byFolder.Count == 1 ? byFolder[0] : byPrefix.Count == 1 ? byPrefix[0] : null;
            if (character == null) continue;
            var match = Regex.Match(id, @"(?:^|_)(head|torso|legs|body|weapon|outfit|mask|arms|w(?=\d))(?=\d|_|$)", RegexOptions.IgnoreCase);
            if (!match.Success) continue;
            var category = match.Groups[1].Value.ToLowerInvariant() switch { "head" => "Head", "torso" => "Torso", "legs" => "Legs", "body" => "Body", "weapon" or "w" => "Weapon", "outfit" => "Outfit", _ => "Other" };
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
        var item = Items.FirstOrDefault(i => i.Id.Equals(id, StringComparison.OrdinalIgnoreCase)) ?? throw new KeyNotFoundException($"Unknown item: {id}");
        var character = Characters.First(c => c.Code == item.CharacterCode);
        var m = Regex.Match(item.Id, @"^[^_]+_(head|torso|legs|weapon|body|outfit|mask|arms|w)_?(\d+)(.*)$", RegexOptions.IgnoreCase);
        if (!m.Success) return new(item.Id,character.Code,character.Name,item.Category,item.IconPath,"fallback",[],[],false,$"{item.Id}\nNo matching model found.");
        var slot = m.Groups[1].Value;
        var digits = m.Groups[2].Value;
        var variant = m.Groups[3].Value;
        var prefixes = character.Prefixes.Concat(Items.Where(i => i.CharacterCode == character.Code).Select(i => i.Id.Split('_')[0])).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var paths = provider.Files.Keys.Where(p => p.EndsWith(".uasset",StringComparison.OrdinalIgnoreCase) && (p.Contains($"/DBDCharacters/{character.Code}/",StringComparison.OrdinalIgnoreCase) || p.Contains($"/{character.Code}/",StringComparison.OrdinalIgnoreCase) || p.Contains("/Content/Characters/",StringComparison.OrdinalIgnoreCase))).ToArray();
        var slots = slot.Equals("outfit",StringComparison.OrdinalIgnoreCase) ? new[] {"Head","Torso","Legs"} : slot.Equals("w",StringComparison.OrdinalIgnoreCase) || slot.Equals("weapon",StringComparison.OrdinalIgnoreCase) ? new[] {"Weapon", "W"} : new[] {slot};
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
                    var n = Regex.Match(name, Regex.Escape(s) + @"(?:_?ACC)?_?(\d+)(.*)$",RegexOptions.IgnoreCase);
                    if (!n.Success) return false;
                    var same = exact ? n.Groups[1].Value == digits : long.TryParse(n.Groups[1].Value,out var a) && long.TryParse(digits,out var b) && a == b;
                    if (!same) return false;
                    var suffix = n.Groups[2].Value;
                    return mesh ? suffix.Length == 0 || Regex.IsMatch(suffix, @"^[A-Za-z]$") || suffix.Equals(variant,StringComparison.OrdinalIgnoreCase) : suffix.Equals(variant,StringComparison.OrdinalIgnoreCase);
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
        if ((slot.Equals("head",StringComparison.OrdinalIgnoreCase) || slot.Equals("outfit",StringComparison.OrdinalIgnoreCase)) && meshes.Count > 0)
        {
            var baseHeads = paths.Where(p => (p.Contains($"/DBDCharacters/{character.Code}/",StringComparison.OrdinalIgnoreCase) || p.Contains("/Content/Characters/",StringComparison.OrdinalIgnoreCase)) && prefixes.Any(prefix => Path.GetFileNameWithoutExtension(p).Equals($"SKM_{prefix}_Head00",StringComparison.OrdinalIgnoreCase) || Path.GetFileNameWithoutExtension(p).Equals($"SKM_{prefix}_Head000",StringComparison.OrdinalIgnoreCase))).ToList();
            if (baseHeads.Count == 0) baseHeads = paths.Where(p => p.Contains($"/DBDCharacters/{character.Code}/",StringComparison.OrdinalIgnoreCase) && p.Contains("/Heads/",StringComparison.OrdinalIgnoreCase) && Regex.IsMatch(Path.GetFileNameWithoutExtension(p), @"^SKM_.+_Head00(?:0)?$",RegexOptions.IgnoreCase)).ToList();
            foreach (var head in baseHeads) if (!meshes.Contains(head,StringComparer.OrdinalIgnoreCase)) meshes.Add(head);
            baseHeadIncluded = baseHeads.Count > 0;
        }
        meshes.Sort(StringComparer.OrdinalIgnoreCase); materials.Sort(StringComparer.OrdinalIgnoreCase);
        var text = item.Id + "\n" + string.Join("\n",meshes.Concat(materials));
        return new(item.Id,character.Code,character.Name,item.Category,item.IconPath,matchMode,meshes,materials,baseHeadIncluded,text);
    }
    public void Dispose() => provider.Dispose();
}
