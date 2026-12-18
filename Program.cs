using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using CUE4Parse.Compression;
using CUE4Parse.Encryption.Aes;
using CUE4Parse.FileProvider;
using CUE4Parse.MappingsProvider.Usmap;
using CUE4Parse.UE4.Assets.Exports;
using CUE4Parse.UE4.Assets.Exports.Material;
using CUE4Parse.UE4.Assets.Exports.SkeletalMesh;
using CUE4Parse.UE4.Assets.Exports.StaticMesh;
using CUE4Parse.UE4.Assets.Exports.Texture;
using CUE4Parse.UE4.Objects.Core.Misc;
using CUE4Parse.UE4.Versions;
using CUE4Parse_Conversion;
using CUE4Parse_Conversion.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace DbdExtract;

internal sealed class AppConfig
{
    public string SettingsPath { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "FModel", "AppSettings.json");
    public string? PaksDir { get; set; }
    public string? AesKey { get; set; }
    public string? UsmapPath { get; set; }
    public string? MappingEndpointUrl { get; set; }
    public string? GameVersion { get; set; }
    public string? MappingBuild { get; set; }
    public EGame UeVersion { get; set; } = EGame.GAME_DeadByDaylight_Old;
    public bool UeVersionExplicit { get; set; }
}

internal static class Program
{
    internal const string DefaultMappingUrl = "https://masusder.github.io/FModel-DbdMappings/index.json";
    internal const string DefaultAesKey = "0x22b1639b548124925cf7b9cbaa09f9ac295fcf0324586d6b37ee1d42670b39b3";
    private const string DefaultMappingsDir = @"C:\Tools\FModel\Mappings";

    public static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        if (args.Length > 0 && args[0] is "-h" or "--help" or "help")
        {
            PrintHelp();
            return 0;
        }

        try
        {
            var cmd = args.Length == 0 ? "ui" : args[0].ToLowerInvariant();
            var rest = args.Skip(1).ToArray();
            var cfg = ParseGlobalFlags(rest, out var cmdArgs);
            LoadSavedSettings(cfg);
            LoadFModelSettings(cfg, useMapping: cmd != "ui");
            if (string.IsNullOrWhiteSpace(cfg.AesKey)) cfg.AesKey = DefaultAesKey;
            AutoDetectSettings(cfg, useMapping: cmd != "ui");

            return cmd switch
            {
                "ui" => await WebServer.Run(cfg, cmdArgs),
                "info" => RunInfo(cfg),
                "sync-map" => await RunSyncMap(cfg, cmdArgs),
                "search" => RunSearch(cfg, cmdArgs),
                "export" => await RunExport(cfg, cmdArgs),
                _ => Fail($"Unknown command '{cmd}'. Run '\"SKI Skin Picker.exe\" --help'.")
            };
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"ERROR: {ex.Message}");
            if (Environment.GetEnvironmentVariable("DBD_EXTRACT_DEBUG") == "1")
                Console.Error.WriteLine(ex.ToString());
            return 1;
        }
    }

    private static void PrintHelp()
    {
        Console.WriteLine("""
dbd-extract — Headless Dead by Daylight asset search & extractor (CUE4Parse)

Usage:
  "SKI Skin Picker.exe" ui [--port 5678] [--no-browser]
  "SKI Skin Picker.exe" info [global-flags]
  "SKI Skin Picker.exe" search <keyword...> [--limit 50] [--ext .uasset] [--dir <prefix>] [--json] [global-flags]
  "SKI Skin Picker.exe" export <assetPath> --out <dir> [--lod first|all] [--no-textures] [--no-props] [global-flags]
  "SKI Skin Picker.exe" sync-map [--version latest] [--url <index.json>] [--out <dir>] [global-flags]

Global flags (auto-loaded from %APPDATA%\FModel\AppSettings.json if omitted):
  --settings <path>   Path to FModel AppSettings.json
  --paks <dir>        Path to DeadByDaylight\Content\Paks
  --aes <0x...>       Main AES key hex string
  --usmap <path>      Path to .usmap mappings file
  --ue <int|EGame>    UE version enum name or integer (e.g. GAME_UE5_7 or 84279301)
""");
    }

    private static int Fail(string msg)
    {
        Console.Error.WriteLine($"ERROR: {msg}");
        return 1;
    }

    private static AppConfig ParseGlobalFlags(string[] args, out List<string> remaining)
    {
        var cfg = new AppConfig();
        remaining = new List<string>();
        for (int i = 0; i < args.Length; i++)
        {
            var a = args[i];
            if (a == "--settings" && i + 1 < args.Length) { cfg.SettingsPath = args[++i]; continue; }
            if (a == "--paks" && i + 1 < args.Length) { cfg.PaksDir = args[++i]; continue; }
            if (a == "--aes" && i + 1 < args.Length) { cfg.AesKey = args[++i]; continue; }
            if (a == "--usmap" && i + 1 < args.Length) { cfg.UsmapPath = args[++i]; continue; }
            if (a == "--ue" && i + 1 < args.Length)
            {
                var raw = args[++i];
                if (int.TryParse(raw, out var iv)) cfg.UeVersion = (EGame)iv;
                else if (Enum.TryParse<EGame>(raw, true, out var ev)) cfg.UeVersion = ev;
                else throw new ArgumentException($"Invalid --ue value: {raw}");
                cfg.UeVersionExplicit = true;
                continue;
            }
            remaining.Add(a);
        }
        return cfg;
    }

    internal static void LoadSavedSettings(AppConfig cfg)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "dbd-extract.config.json");
        if (!File.Exists(path)) return;
        var saved = JObject.Parse(File.ReadAllText(path));
        cfg.PaksDir ??= (string?)saved["paksDir"];
        cfg.AesKey ??= (string?)saved["aesKey"];
        cfg.UsmapPath ??= (string?)saved["usmapPath"];
        cfg.GameVersion = (string?)saved["gameVersion"];
        cfg.MappingBuild = (string?)saved["mappingBuild"];
        if (!cfg.UeVersionExplicit && Enum.TryParse<EGame>((string?)saved["ueVersion"], true, out var version)) { cfg.UeVersion = version; cfg.UeVersionExplicit = true; }
    }

    internal static AppConfig DetectSettings()
    {
        var probe = new AppConfig();
        LoadFModelSettings(probe, useMapping: false);
        AutoDetectSettings(probe, useMapping: false);
        return probe;
    }

    internal static void LoadFModelSettings(AppConfig cfg, bool useMapping)
    {
        if (!File.Exists(cfg.SettingsPath)) return;
        var root = JObject.Parse(File.ReadAllText(cfg.SettingsPath));

        var gameDir = root["GameDirectory"]?.ToString();
        cfg.PaksDir ??= gameDir;

        if (root["PerDirectory"] is JObject perDir)
        {
            JToken? entry = null;
            if (!string.IsNullOrEmpty(cfg.PaksDir))
            {
                foreach (var prop in perDir.Properties())
                {
                    if (string.Equals(prop.Name.TrimEnd('\\', '/'), cfg.PaksDir.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase))
                    {
                        entry = prop.Value;
                        break;
                    }
                }
            }
            entry ??= perDir.Properties().FirstOrDefault(p =>
                p.Value?["GameName"]?.ToString()?.Contains("Dead by Daylight", StringComparison.OrdinalIgnoreCase) == true)?.Value;

            if (entry != null)
            {
                cfg.PaksDir ??= entry["GameDirectory"]?.ToString();
                cfg.AesKey ??= entry["AesKeys"]?["mainKey"]?.ToString();
                if (!cfg.UeVersionExplicit && entry["UeVersion"] != null && int.TryParse(entry["UeVersion"]!.ToString(), out var ueInt))
                {
                    cfg.UeVersion = (EGame)ueInt;
                }
                if (entry["Endpoints"] is JArray endpoints)
                {
                    foreach (var ep in endpoints)
                    {
                        var fp = ep["FilePath"]?.ToString();
                        var url = ep["Url"]?.ToString();
                        if (!string.IsNullOrEmpty(fp) && fp.EndsWith(".usmap", StringComparison.OrdinalIgnoreCase))
                        {
                            if (useMapping) cfg.UsmapPath ??= fp;
                            cfg.MappingEndpointUrl ??= url;
                            break;
                        }
                    }
                }
            }
        }
    }

    internal static void AutoDetectSettings(AppConfig cfg, bool useMapping)
    {
        if (string.IsNullOrWhiteSpace(cfg.PaksDir) || !Directory.Exists(cfg.PaksDir))
        {
            var candidates = new List<string>();
            var steamRoots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (OperatingSystem.IsWindows())
                {
                    foreach (var value in new[] {
                        Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null),
                        Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath", null) })
                        if (value is string path && !string.IsNullOrWhiteSpace(path)) steamRoots.Add(path);
                }
            }
            catch (Exception ex) { Console.Error.WriteLine($"Steam registry: {ex.Message}"); }
            steamRoots.Add(@"C:\Program Files (x86)\Steam");
            foreach (var root in steamRoots)
            {
                var libraries = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { root };
                try
                {
                    var vdf = Path.Combine(root, "steamapps", "libraryfolders.vdf");
                    if (File.Exists(vdf))
                        foreach (Match match in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s*\"((?:\\\\\\\\|[^\"])*)\"", RegexOptions.IgnoreCase))
                            libraries.Add(match.Groups[1].Value.Replace(@"\\", @"\"));
                }
                catch (Exception ex) { Console.Error.WriteLine($"Steam libraries: {ex.Message}"); }
                foreach (var library in libraries)
                    candidates.Add(Path.Combine(library, "steamapps", "common", "Dead by Daylight", "DeadByDaylight", "Content", "Paks"));
            }
            try
            {
                var epicFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Epic", "UnrealEngineLauncher", "LauncherInstalled.dat");
                if (File.Exists(epicFile))
                    foreach (var entry in JObject.Parse(File.ReadAllText(epicFile))["InstallationList"] ?? new JArray())
                    {
                        var location = (string?)entry["InstallLocation"];
                        if (!string.IsNullOrWhiteSpace(location)) candidates.Add(Path.Combine(location, "DeadByDaylight", "Content", "Paks"));
                    }
            }
            catch (Exception ex) { Console.Error.WriteLine($"Epic libraries: {ex.Message}"); }
            foreach (var drive in "CDEFG")
                foreach (var root in new[] { $@"{drive}:\Program Files (x86)\Steam", $@"{drive}:\Steam", $@"{drive}:\SteamLibrary" })
                    candidates.Add(Path.Combine(root, "steamapps", "common", "Dead by Daylight", "DeadByDaylight", "Content", "Paks"));
            foreach (var drive in "CDEFG")
                foreach (var game in new[] { "DeadByDaylight", "Dead by Daylight" })
                    candidates.Add(Path.Combine($@"{drive}:\Program Files\Epic Games", game, "DeadByDaylight", "Content", "Paks"));
            foreach (var candidate in candidates)
            {
                try
                {
                    if (Directory.Exists(candidate) && Directory.EnumerateFiles(candidate).Any(f =>
                        f.EndsWith(".pak", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".ucas", StringComparison.OrdinalIgnoreCase)))
                    { cfg.PaksDir = candidate; break; }
                }
                catch (Exception ex) { Console.Error.WriteLine($"Paks detection: {ex.Message}"); }
            }
        }
        if (useMapping && (string.IsNullOrWhiteSpace(cfg.UsmapPath) || !File.Exists(cfg.UsmapPath)))
        {
            try
            {
                var dir = Path.Combine(AppContext.BaseDirectory, "mappings");
                if (Directory.Exists(dir)) cfg.UsmapPath = Directory.EnumerateFiles(dir, "*.usmap").OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
            }
            catch (Exception ex) { Console.Error.WriteLine($"Mapping detection: {ex.Message}"); }
        }
    }

    private static void InitNativeCompression(out string? oodlePath, out string? zlibPath)
    {
        oodlePath = null;
        zlibPath = null;
        var baseDir = AppContext.BaseDirectory;
        var candidatesOodle = new[]
        {
            Path.Combine(baseDir, "oodle-data-shared.dll"),
            Path.Combine(baseDir, OodleHelper.OODLE_NAME_CURRENT),
            @"C:\Tools\FModel\Output\.data\oodle-data-shared.dll"
        };
        var candidatesZlib = new[]
        {
            Path.Combine(baseDir, "zlib-ng2.dll"),
            Path.Combine(baseDir, ZlibHelper.DLL_NAME),
            @"C:\Tools\FModel\Output\.data\zlib-ng2.dll"
        };

        oodlePath = candidatesOodle.FirstOrDefault(File.Exists);
        if (oodlePath != null)
        {
            OodleHelper.Initialize(oodlePath);
        }
        else
        {
            var target = Path.Combine(baseDir, OodleHelper.OODLE_NAME_CURRENT);
            if (OodleHelper.DownloadOodleDll(ref target))
            {
                OodleHelper.Initialize(target);
                oodlePath = target;
            }
        }

        zlibPath = candidatesZlib.FirstOrDefault(File.Exists);
        if (zlibPath != null)
        {
            ZlibHelper.Initialize(zlibPath);
        }
        else
        {
            var target = Path.Combine(baseDir, ZlibHelper.DLL_NAME);
            if (ZlibHelper.DownloadDll(target))
            {
                ZlibHelper.Initialize(target);
                zlibPath = target;
            }
        }
    }

    internal static DefaultFileProvider CreateProvider(AppConfig cfg, out string? oodlePath, out string? zlibPath)
    {
        if (string.IsNullOrWhiteSpace(cfg.PaksDir) || !Directory.Exists(cfg.PaksDir))
            throw new DirectoryNotFoundException($"Paks directory not found: {cfg.PaksDir ?? "(null)"}");

        InitNativeCompression(out oodlePath, out zlibPath);

        var versions = new VersionContainer(cfg.UeVersion);
        var provider = new DefaultFileProvider(cfg.PaksDir, SearchOption.TopDirectoryOnly, versions, StringComparer.OrdinalIgnoreCase);

        if (!string.IsNullOrWhiteSpace(cfg.UsmapPath) && File.Exists(cfg.UsmapPath))
        {
            provider.MappingsContainer = new FileUsmapTypeMappingsProvider(cfg.UsmapPath);
        }

        provider.Initialize();

        if (!string.IsNullOrWhiteSpace(cfg.AesKey))
        {
            provider.SubmitKey(new FGuid(), new FAesKey(cfg.AesKey));
        }

        provider.LoadVirtualPaths();
        return provider;
    }

    private static int RunInfo(AppConfig cfg)
    {
        var sw = Stopwatch.StartNew();
        using var provider = CreateProvider(cfg, out var oodle, out var zlib);
        sw.Stop();
        var info = new
        {
            status = "ok",
            paksDir = cfg.PaksDir,
            ueVersion = cfg.UeVersion.ToString(),
            ueVersionInt = (int)cfg.UeVersion,
            aesConfigured = !string.IsNullOrWhiteSpace(cfg.AesKey),
            usmapPath = cfg.UsmapPath,
            usmapExists = !string.IsNullOrWhiteSpace(cfg.UsmapPath) && File.Exists(cfg.UsmapPath),
            mappingEndpoint = cfg.MappingEndpointUrl ?? DefaultMappingUrl,
            oodleDll = oodle,
            zlibDll = zlib,
            mountedFiles = provider.Files.Count,
            initMs = sw.ElapsedMilliseconds
        };
        Console.WriteLine(JsonConvert.SerializeObject(info, Formatting.Indented));
        return 0;
    }

    internal static async Task<int> RunSyncMap(AppConfig cfg, List<string> args)
    {
        string version = "latest";
        string url = cfg.MappingEndpointUrl ?? DefaultMappingUrl;
        string outDir = !string.IsNullOrWhiteSpace(cfg.UsmapPath)
            ? (Path.GetDirectoryName(cfg.UsmapPath) ?? DefaultMappingsDir)
            : DefaultMappingsDir;

        for (int i = 0; i < args.Count; i++)
        {
            if (args[i] == "--version" && i + 1 < args.Count) version = args[++i];
            else if (args[i] == "--url" && i + 1 < args.Count) url = args[++i];
            else if (args[i] == "--out" && i + 1 < args.Count) outDir = args[++i];
        }

        Directory.CreateDirectory(outDir);
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("dbd-extract/1.0");

        var indexJson = await http.GetStringAsync(url);
        var root = JObject.Parse(indexJson);
        var entry = root[version] ?? throw new KeyNotFoundException($"Version '{version}' not found in {url}");
        var mapUrl = entry["url"]?.ToString() ?? throw new InvalidOperationException("Missing 'url' field.");
        var fileName = entry["fileName"]?.ToString() ?? $"{version}.usmap";

        var bytes = await http.GetByteArrayAsync(mapUrl);
        var destPath = Path.Combine(outDir, fileName);
        await File.WriteAllBytesAsync(destPath, bytes);

        Console.WriteLine(JsonConvert.SerializeObject(new
        {
            status = "ok",
            version,
            fileName,
            sourceUrl = mapUrl,
            savedPath = destPath,
            bytes = bytes.Length
        }, Formatting.Indented));
        return 0;
    }

    private static int RunSearch(AppConfig cfg, List<string> args)
    {
        int limit = 50;
        string ext = ".uasset";
        string? dirFilter = null;
        bool asJson = false;
        var keywords = new List<string>();

        for (int i = 0; i < args.Count; i++)
        {
            var a = args[i];
            if (a == "--limit" && i + 1 < args.Count) { limit = int.Parse(args[++i]); continue; }
            if (a == "--ext" && i + 1 < args.Count) { ext = args[++i]; continue; }
            if (a == "--dir" && i + 1 < args.Count) { dirFilter = args[++i].Replace('\\', '/'); continue; }
            if (a == "--json") { asJson = true; continue; }
            keywords.Add(a);
        }

        if (keywords.Count == 0 && string.IsNullOrEmpty(dirFilter))
            return Fail("Provide at least one search keyword or --dir.");

        using var provider = CreateProvider(cfg, out _, out _);

        var query = provider.Files.Keys.AsEnumerable();
        if (!string.IsNullOrEmpty(ext) && ext != "*")
            query = query.Where(k => k.EndsWith(ext, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrEmpty(dirFilter))
            query = query.Where(k => k.Contains(dirFilter, StringComparison.OrdinalIgnoreCase));
        foreach (var kw in keywords)
        {
            var term = kw;
            query = query.Where(k => k.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        var allMatches = query.OrderBy(k => k, StringComparer.OrdinalIgnoreCase).ToList();
        var shown = limit > 0 ? allMatches.Take(limit).ToList() : allMatches;

        if (asJson)
        {
            Console.WriteLine(JsonConvert.SerializeObject(new
            {
                status = "ok",
                keywords,
                totalMatches = allMatches.Count,
                returned = shown.Count,
                matches = shown
            }, Formatting.Indented));
        }
        else
        {
            foreach (var m in shown) Console.WriteLine(m);
            Console.Error.WriteLine($"Found {allMatches.Count} match(es) (showing {shown.Count}).");
        }
        return 0;
    }

    private static async Task<int> RunExport(AppConfig cfg, List<string> args)
    {
        string? assetPath = null;
        string? outDir = null;
        bool exportTextures = true;
        bool exportProps = true;
        var meshQuality = EMeshQuality.Highest;

        for (int i = 0; i < args.Count; i++)
        {
            var a = args[i];
            if ((a == "--out" || a == "-o") && i + 1 < args.Count) { outDir = args[++i]; continue; }
            if (a == "--lod" && i + 1 < args.Count)
            {
                var lv = args[++i].ToLowerInvariant();
                meshQuality = lv == "all" ? EMeshQuality.All : EMeshQuality.Highest;
                continue;
            }
            if (a == "--no-textures") { exportTextures = false; continue; }
            if (a == "--no-props") { exportProps = false; continue; }
            if (assetPath == null && !a.StartsWith('-')) { assetPath = a; continue; }
        }

        if (string.IsNullOrWhiteSpace(assetPath))
            return Fail("Missing <assetPath>. Usage: \"SKI Skin Picker.exe\" export <assetPath> --out <dir>");
        if (string.IsNullOrWhiteSpace(outDir))
            return Fail("Missing --out <dir>. Usage: \"SKI Skin Picker.exe\" export <assetPath> --out <dir>");

        outDir = Path.GetFullPath(outDir);
        Directory.CreateDirectory(outDir);

        using var provider = CreateProvider(cfg, out _, out _);

        var resolvedPath = ResolveAssetPath(provider, assetPath);
        var pkg = provider.LoadPackage(resolvedPath);
        var exports = pkg.GetExports().ToList();
        if (exports.Count == 0)
            return Fail($"Package loaded but contained 0 exports: {resolvedPath}");

        var options = new ExportOptions(
            meshFormat: EMeshFormat.ActorX,
            naniteMeshFormat: ENaniteMeshFormat.NaniteOnly,
            meshQuality: meshQuality,
            texturePlatform: ETexturePlatform.DesktopMobile,
            textureFormat: ETextureFormat.Png,
            exportMaterials: exportTextures,
            exportMorphTargets: true,
            socketFormat: ESocketFormat.None
        );

        var primary = exports.FirstOrDefault(e => e is USkeletalMesh or UStaticMesh or UTexture or UMaterialInterface)
                      ?? exports[0];

        var beforeFiles = SnapshotFiles(outDir);
        var session = new ExportSession();
        var isDataTable = primary.ExportType == "DataTable";
        if (!isDataTable) session.Add(primary);
        var sessionResults = isDataTable ? [] : await session.RunAsync(outDir, options);

        var errors = new List<string>();
        foreach (var r in sessionResults)
        {
            if (!r.Success && r.Error != null)
                errors.Add($"{r.ObjectPath}: {r.Error.Message}");
        }

        // Write full properties JSON alongside exported assets
        if (exportProps || isDataTable)
        {
            var baseName = SanitizeFileName(primary.Name);
            var propsJsonPath = Path.Combine(outDir, $"{baseName}.props.json");
            await File.WriteAllTextAsync(propsJsonPath, JsonConvert.SerializeObject(exports, Formatting.Indented), Encoding.UTF8);
        }

        var afterFiles = SnapshotFiles(outDir);
        var createdFiles = afterFiles
            .Where(kv => !beforeFiles.TryGetValue(kv.Key, out var oldTs) || kv.Value != oldTs)
            .Select(kv => kv.Key)
            .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var pskFiles = createdFiles.Where(f => f.EndsWith(".psk", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".pskx", StringComparison.OrdinalIgnoreCase)).ToList();
        var pngFiles = createdFiles.Where(f => f.EndsWith(".png", StringComparison.OrdinalIgnoreCase)).ToList();
        var jsonFiles = createdFiles.Where(f => f.EndsWith(".json", StringComparison.OrdinalIgnoreCase)).ToList();
        var otherFiles = createdFiles.Except(pskFiles).Except(pngFiles).Except(jsonFiles).ToList();

        bool ok = (isDataTable || sessionResults.Any(r => r.Success)) && createdFiles.Count > 0;
        Console.WriteLine(JsonConvert.SerializeObject(new
        {
            status = ok ? "ok" : "partial",
            asset = resolvedPath,
            primaryExport = primary.Name,
            primaryType = primary.ExportType,
            outDir,
            counts = new
            {
                psk = pskFiles.Count,
                png = pngFiles.Count,
                json = jsonFiles.Count,
                other = otherFiles.Count
            },
            psk = pskFiles,
            png = pngFiles,
            json = jsonFiles,
            other = otherFiles,
            errors
        }, Formatting.Indented));

        return ok ? 0 : 2;
    }

    private static string ResolveAssetPath(DefaultFileProvider provider, string input)
    {
        var norm = input.Trim().Replace('\\', '/').TrimStart('/');
        if (provider.Files.ContainsKey(norm)) return norm;
        if (!norm.EndsWith(".uasset", StringComparison.OrdinalIgnoreCase) && provider.Files.ContainsKey(norm + ".uasset"))
            return norm + ".uasset";

        if (norm.StartsWith("Game/", StringComparison.OrdinalIgnoreCase))
        {
            var mapped = "DeadByDaylight/Content/" + norm["Game/".Length..];
            if (provider.Files.ContainsKey(mapped)) return mapped;
            if (provider.Files.ContainsKey(mapped + ".uasset")) return mapped + ".uasset";
        }

        var suffixMatches = provider.Files.Keys
            .Where(k => k.EndsWith("/" + norm, StringComparison.OrdinalIgnoreCase)
                     || k.EndsWith("/" + norm + ".uasset", StringComparison.OrdinalIgnoreCase))
            .OrderBy(k => k.Length)
            .ToList();
        if (suffixMatches.Count == 1) return suffixMatches[0];
        if (suffixMatches.Count > 1)
            throw new InvalidOperationException($"Ambiguous asset '{input}'. Matches:\n  " + string.Join("\n  ", suffixMatches.Take(10)));

        throw new FileNotFoundException($"Asset not found in mounted Paks: {input}");
    }

    private static Dictionary<string, DateTime> SnapshotFiles(string dir)
    {
        var map = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
        if (!Directory.Exists(dir)) return map;
        foreach (var f in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
        {
            map[f] = File.GetLastWriteTimeUtc(f);
        }
        return map;
    }

    private static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var sb = new StringBuilder(name.Length);
        foreach (var c in name) sb.Append(invalid.Contains(c) ? '_' : c);
        return sb.ToString();
    }
}
