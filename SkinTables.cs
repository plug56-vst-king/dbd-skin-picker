using Newtonsoft.Json.Linq;
using CUE4Parse.FileProvider;
using CUE4Parse.UE4.Assets;
using System.Text.RegularExpressions;

namespace DbdExtract;

// Partial, layout-checked reader. The current mapping fails inside UIData;
// don't deserialize that tail or infer references by name-map proximity.
internal sealed class SkinTables
{
    static readonly StringComparer CI = StringComparer.OrdinalIgnoreCase;
    readonly Dictionary<string,string?> packages = new(CI);
    readonly Dictionary<string,string?> meshes = new(CI);
    readonly Dictionary<string,string?> outfits = new(CI);
    readonly Dictionary<string,string[]> attachments = new(CI);
    readonly Dictionary<string,string?> replacements = new(CI);
    readonly HashSet<string> rows = new(CI);
    readonly Dictionary<string,string?> blueprintCache = new(CI);
    readonly HashSet<string> proxies = new(CI);
    static string Key(string character,string id) => character+"|"+id;
    public string[] Attachments(string character,string id) => attachments.GetValueOrDefault(Key(character,id)) ?? [];
    public string? Replacement(string character,string id,string material) => replacements.GetValueOrDefault(Key(character,id)+"|"+material);
    public bool HasRow(string character,string id) => rows.Contains(Key(character,id));
    public bool HasReplacementKey(string character,string id,string material) => replacements.ContainsKey(Key(character,id)+"|"+material);
    public bool Proxy(string character,string id) => proxies.Contains(Key(character,id));

    // Only a default object's explicit, visible mesh is eligible. Animation,
    // effects and skeleton references are not renderable attachments.
    string? Blueprint(DefaultFileProvider provider,string path)
    {
        if (blueprintCache.TryGetValue(path,out var cached)) return cached;
        string? result = null;
        try
        {
            var expected = "Default__"+Path.GetFileNameWithoutExtension(path)+"_C";
            var obj = provider.LoadPackage(path).GetExports().SingleOrDefault(x=>CI.Equals(x.Name,expected));
            if (obj!=null && JObject.FromObject(obj)["Properties"] is JObject props &&
                (bool?)props["bHiddenInGame"]!=true && (bool?)props["bVisible"]!=false)
            {
                var mesh = (props["SkeletalMesh"] ?? props["StaticMesh"]) as JObject;
                var asset = ((string?)mesh?["ObjectPath"])?.Split('.')[0];
                if (asset!=null && asset.Contains("/Models/",StringComparison.OrdinalIgnoreCase) &&
                    !Regex.IsMatch(asset,@"DSkeleton|DWeapon|Dummy|Placeholder|/Effects/",RegexOptions.IgnoreCase))
                    result = Package(asset);
            }
        }
        catch (Exception e) { Console.Error.WriteLine($"Blueprint skipped {path}: {e.GetType().Name}"); }
        return blueprintCache[path] = result;
    }

    public string? Package(string path) => packages.GetValueOrDefault(path);
    public string? Mesh(string character,string id) => meshes.GetValueOrDefault(Key(character,id));
    public string[]? Parts(string character,string id) => outfits.GetValueOrDefault(Key(character,id))?.Split('|');

    static void Unique(Dictionary<string,string?> index, string id, string path)
    {
        if (!index.TryAdd(id,path) && !CI.Equals(index[id],path)) index[id] = null;
    }

    public SkinTables(DefaultFileProvider provider, List<Skin> items, Action<string, int?>? reportProgress = null)
    {
        var known = new Dictionary<string,List<Skin>>(CI);
        foreach (var item in items)
        {
            if (!known.TryGetValue(item.Id,out var list)) known[item.Id] = list = [];
            list.Add(item);
        }
        string Pad(string id)
        {
            var m = Regex.Match(id, @"^([SK])(\d{2})(_.*)$", RegexOptions.IgnoreCase);
            return m.Success ? m.Groups[1].Value+"0"+m.Groups[2].Value+m.Groups[3].Value : id;
        }
        string Unpad(string id)
        {
            var m = Regex.Match(id, @"^([SK])0(\d{2})(_.*)$", RegexOptions.IgnoreCase);
            return m.Success ? m.Groups[1].Value+m.Groups[2].Value+m.Groups[3].Value : id;
        }
        Skin? Known(string raw, string? tableChar)
        {
            Skin? One(string id)
            {
                if (!known.TryGetValue(id,out var list)) return null;
                var matches = tableChar == null ? list : list.Where(x=>CI.Equals(x.CharacterCode,tableChar)).ToList();
                return matches.Count == 1 ? matches[0] : null;
            }
            return One(raw) ?? One(Pad(raw)) ?? One(Unpad(raw));
        }
        var tables = new List<string>();
        foreach (var path in provider.Files.Keys)
        {
            if (!path.EndsWith(".uasset",StringComparison.OrdinalIgnoreCase)) continue;
            int cut = path.LastIndexOf("/Content/",StringComparison.OrdinalIgnoreCase);
            if (cut < 0) continue;
            var mount = path.StartsWith("DeadByDaylight/Content/",StringComparison.OrdinalIgnoreCase) ? "Game" : Path.GetFileName(path[..cut]);
            Unique(packages,"/"+mount+path[(cut+8)..^7],path);
            if (CI.Equals(Path.GetFileName(path),"CustomizationItemDB.uasset") || CI.Equals(Path.GetFileName(path),"OutfitDB.uasset")) tables.Add(path);
        }
        for (var index = 0; index < tables.Count; index++)
        {
            reportProgress?.Invoke("tables", index * 100 / tables.Count);
            var path = tables[index];
            try
            {
                if (provider.LoadPackage(path) is not IoPackage db) continue;
                var names = db.NameMap.Select(n=>n.Name ?? "").ToArray();
                var bytes = provider.Files[path].Read();
                string Name(int i)
                {
                    var k = BitConverter.ToInt32(bytes,i);
                    return (uint)k < names.Length && BitConverter.ToInt32(bytes,i+4)==0 ? names[k] : "";
                }
                bool outfit = CI.Equals(Path.GetFileName(path),"OutfitDB.uasset");
                var charMatch = Regex.Match(path, @"/([SK]\d{2,3})/", RegexOptions.IgnoreCase);
                string? tableChar = charMatch.Success ? charMatch.Groups[1].Value.ToUpperInvariant() : null;
                string? row = null;
                Skin? rowItem = null;
                for (int i=0; i<=bytes.Length-39; i++)
                {
                    if (!outfit)
                    {
                        // FName, unversioned header (40 fields), 8-byte zero mask,
                        // category byte, then ItemMesh (package, object, empty subpath).
                        if (bytes[i+8]!=0x80 || bytes[i+9]!=0x51 || (bytes[i+10]&3)!=0) continue;
                        if (Name(i).Length==0) continue;
                        var raw = Name(i);
                        var item = Known(raw,tableChar);
                        if (item?.Category=="Outfit") continue;
                        string obj = Name(i+27), soft = Name(i+19);
                        if (obj.Length==0 || !CI.Equals(Path.GetFileName(soft),obj) || BitConverter.ToInt32(bytes,i+35)!=0
                            || !(soft.Contains("/Models/",StringComparison.OrdinalIgnoreCase) || soft.Contains("/Weapons/",StringComparison.OrdinalIgnoreCase) || soft.Contains("/Weapon/",StringComparison.OrdinalIgnoreCase))
                            || obj.StartsWith("BP_")) continue;
                        string charCode = item?.CharacterCode ?? tableChar ?? "";
                        if (charCode.Length==0) continue;
                        string itemId = item?.Id ?? raw;
                        string rowKey = Key(charCode,itemId);
                        rows.Add(rowKey);
                        var proxy = Regex.IsMatch(obj,@"DSkeleton|DWeapon|Dummy|Placeholder",RegexOptions.IgnoreCase);
                        if (proxy) proxies.Add(rowKey);
                        else if (Package(soft) is string mesh) Unique(meshes,rowKey,mesh);
                        var extras = new HashSet<string>(CI);
                        // Bound the supported row prefix by the next row or its UI icon.
                        // Each soft reference requires matching package, object and empty subpath.
                        for (int j=i+39; j<=bytes.Length-40; j++)
                        {
                            if (bytes[j+8]==128 && bytes[j+9]==81 && Name(j).Length>0) break;
                            var asset = Name(j);
                            if (!asset.StartsWith('/') || BitConverter.ToInt32(bytes,j+16)!=0) continue;
                            var leaf = Path.GetFileName(asset);
                            if (CI.Equals(leaf,Name(j+8)) && asset.Contains("/Icons/Customization/")) break;
                            if (asset.Contains("/Effects/",StringComparison.OrdinalIgnoreCase)) continue;
                            if (leaf.StartsWith("BP_") && CI.Equals(leaf+"_C",Name(j+8)) &&
                                (asset.Contains("/Models/") || asset.Contains("/Weapons/") || asset.Contains("/Weapon/") || asset.Contains("/Data/BPs/",StringComparison.OrdinalIgnoreCase)) &&
                                Package(asset) is string bp && Blueprint(provider,bp) is string extra)
                                extras.Add(extra);
                            if (!CI.Equals(leaf,Name(j+8)) || Package(asset) is not string source) continue;
                            if (proxy && item?.Category=="Head" && asset.Contains("/Models/Masks/") && leaf.EndsWith("_REF"))
                                Unique(meshes,rowKey,source);
                            // Unversioned two-property material override struct, both non-null soft paths.
                            var targetPath = Name(j+20);
                            if (bytes[j-2]==0 && bytes[j-1]==5 &&
                                CI.Equals(Path.GetFileName(targetPath),Name(j+28)) &&
                                BitConverter.ToInt32(bytes,j+36)==0 &&
                                asset.Contains("/Materials/",StringComparison.OrdinalIgnoreCase) &&
                                targetPath.Contains("/Materials/",StringComparison.OrdinalIgnoreCase) &&
                                Package(targetPath) is string target)
                            {
                                var rkey = rowKey+"|"+source;
                                var variant = Regex.Match(itemId, @"(_[A-Za-z0-9]+)$");
                                var suffix = variant.Success ? variant.Groups[1].Value : "";
                                bool Matches(string? p) => p!=null && suffix.Length>0 && Path.GetFileNameWithoutExtension(p).EndsWith(suffix,StringComparison.OrdinalIgnoreCase);
                                if (!replacements.TryGetValue(rkey,out var prev)) replacements[rkey] = target;
                                else if (!CI.Equals(prev,target))
                                {
                                    var pm = Matches(prev); var nm = Matches(target);
                                    // Duplicate source rows sometimes keep the old variant path; keep the one matching this row key.
                                    if (prev==null) { if (nm) replacements[rkey] = target; }
                                    else if (nm != pm) replacements[rkey] = nm ? target : prev;
                                    else replacements[rkey] = null;
                                }
                            }
                        }
                        if (extras.Count>0)
                        {
                            var linked = extras.OrderBy(x=>x,CI).ToArray();
                            if (attachments.TryGetValue(rowKey,out var prior) && !prior.SequenceEqual(linked,CI))
                                linked = [];
                            attachments[rowKey] = linked;
                        }
                        continue;
                    }
                    // Outfit row repeats its key after the header. Accept only one
                    // distinct two- or three-part array from that row, with matching owner.
                    if (bytes[i+8]==0x80 && bytes[i+9]==0x19 && Name(i).Length>0 && Name(i)==Name(i+12))
                    {
                        var skin = Known(Name(i),tableChar);
                        rowItem = skin?.Category=="Outfit" ? skin : null;
                        row = rowItem != null ? Key(rowItem.CharacterCode,rowItem.Id) : null;
                        continue;
                    }
                    var count = BitConverter.ToInt32(bytes,i);
                    if (row==null || rowItem==null || count is not (2 or 3)) continue;
                    var rawParts = count==2 ? new[]{Name(i+4),Name(i+12)} : new[]{Name(i+4),Name(i+12),Name(i+20)};
                    var parts = new List<string>(); var knownParts = new List<Skin>();
                    foreach (var rawPart in rawParts)
                    {
                        var part = Known(rawPart,tableChar);
                        if (part != null)
                        {
                            if (!CI.Equals(part.CharacterCode,rowItem.CharacterCode)) { parts.Clear(); break; }
                            knownParts.Add(part); parts.Add(part.Id);
                        }
                        else parts.Add(rawPart);
                    }
                    if (parts.Count!=count || knownParts.Count<2) continue;
                    var knownIds = knownParts.Select(p=>p.Id).ToHashSet(CI);
                    if (knownIds.Count!=knownParts.Count || parts.Any(string.IsNullOrEmpty)) continue;
                    var slots = knownParts.Select(p=>p.Category).ToHashSet();
                    if (slots.Count!=knownParts.Count) continue;
                    if (!(slots.IsSubsetOf(["Head","Body","Weapon"]) || slots.IsSubsetOf(["Head","Torso","Legs"])
                        || slots.SetEquals(["Torso","Legs","Weapon"]) || slots.SetEquals(["Body","Legs","Weapon"]))) continue;
                    if (count-knownParts.Count > 1) continue;
                    if (count>knownParts.Count)
                    {
                        var prefix = knownParts[0].Id.Split('_')[0];
                        var unknown = rawParts.Where(r=>Known(r,tableChar)==null).ToArray();
                        if (unknown.Length!=1) continue;
                        var up = unknown[0].Split('_')[0];
                        if (!CI.Equals(up,prefix)) continue;
                    }
                    Unique(outfits,row,string.Join('|',parts));
                }
            }
            catch (Exception e) { Console.Error.WriteLine($"SKI table skipped {path}: {e.GetType().Name}"); }
        }
    }
}
