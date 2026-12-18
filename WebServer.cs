using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using CUE4Parse.MappingsProvider.Usmap;
using CUE4Parse.UE4.Assets.Exports.SkeletalMesh;
using CUE4Parse.UE4.Assets.Exports.StaticMesh;
using CUE4Parse.UE4.Assets.Exports.Texture;
using CUE4Parse.UE4.Assets.Exports.Material;
using CUE4Parse.UE4.Versions;
using CUE4Parse_Conversion;
using CUE4Parse_Conversion.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace DbdExtract;

internal record ConfigRequest(string? PaksDir, string? AesKey, string? UsmapPath, string? UeVersion);
internal record SelectionRequest(string[]? ItemIds);
internal record ExtractRequest(string[]? ItemIds, string? OutDir, bool? IncludeTextures, bool? IncludeProps);
internal record FolderRequest(string? Path);
internal record PickRequest(string? InitialPath, string? Title);
internal record StartupProgress(string Stage, int? Percent = null);

internal static class WebServer
{
    private static int latestMappingBusy;

    private static string SafeFolderName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var safe = new string(name.Select(c => invalid.Contains(c) || char.IsControl(c) ? '_' : c).ToArray()).Trim().TrimEnd('.');
        return string.IsNullOrEmpty(safe) ? "Unknown" : safe;
    }
    private static void RequireMapping(AppConfig config)
    {
        if (string.IsNullOrWhiteSpace(config.UsmapPath) || !File.Exists(config.UsmapPath))
            throw new FileNotFoundException("Select a .usmap file in Settings.");
        config.GameVersion = null;
    }

    private static string CleanPath(string? value) => value?.Trim().Trim('"') ?? "";

    private static async Task<string?> PickPathAsync(string? initialPath, string? title, bool folder)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("The file picker is only available on Windows.");
        const string pickerSetup = """
            Add-Type -AssemblyName System.Windows.Forms
            Add-Type @"
            using System;
            using System.Text;
            using System.Runtime.InteropServices;
            using System.Windows.Forms;
            public class SkiOwner : IWin32Window {
              public IntPtr Handle { get; private set; }
              public SkiOwner(IntPtr h) { Handle = h; }
            }
            public static class SkiDialogWin {
              public delegate bool EnumProc(IntPtr hWnd, IntPtr lParam);
              [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr lParam);
              [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
              [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
              [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetClassName(IntPtr hWnd, StringBuilder sb, int max);
              [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
              [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
              [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
              [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hWnd, int cmd);
              public static IntPtr FindDialog(uint targetPid) {
                IntPtr found = IntPtr.Zero;
                EnumWindows((h,l) => {
                  if (!IsWindowVisible(h)) return true;
                  uint pid; GetWindowThreadProcessId(h, out pid);
                  if (pid != targetPid) return true;
                  var cls = new StringBuilder(64); GetClassName(h, cls, 64);
                  if (cls.ToString() == "#32770") { found = h; return false; }
                  return true;
                }, IntPtr.Zero);
                return found;
              }
              public static void Front(IntPtr h) {
                ShowWindow(h, 9);
                SetWindowPos(h, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0040);
                SetForegroundWindow(h);
              }
            }
            "@ -ReferencedAssemblies System.Windows.Forms
            $script:skiPid = $PID
            $script:skiOwner = New-Object SkiOwner([SkiDialogWin]::GetForegroundWindow())
            $script:skiTimer = New-Object System.Windows.Forms.Timer
            $script:skiTimer.Interval = 150
            $script:skiTimer.Add_Tick({
              $handle = [SkiDialogWin]::FindDialog([uint32]$script:skiPid)
              if ($handle -ne [IntPtr]::Zero) {
                [SkiDialogWin]::Front($handle)
                $script:skiTimer.Stop()
              }
            })
            $script:skiTimer.Start()
            """;
        var dialogScript = folder ? """
            $script:skiDialog = New-Object System.Windows.Forms.FolderBrowserDialog
            $script:skiDialog.Description = $env:SKI_DIALOG_TITLE
            $script:skiDialog.ShowNewFolderButton = $false
            $start = $env:SKI_DIALOG_INITIAL
            $validStart = $false
            if ($start) {
              if (Test-Path -LiteralPath $start -PathType Container) { $script:skiDialog.SelectedPath = $start; $validStart = $true }
              else {
                $parent = Split-Path -Parent $start
                if ($parent -and (Test-Path -LiteralPath $parent -PathType Container)) { $script:skiDialog.SelectedPath = $parent; $validStart = $true }
              }
            }
            if (-not $validStart) { $script:skiDialog.SelectedPath = $env:SKI_DIALOG_FALLBACK }
            if ($script:skiDialog.ShowDialog($script:skiOwner) -eq [System.Windows.Forms.DialogResult]::OK -and $script:skiDialog.SelectedPath) {
              [Console]::Out.Write([Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($script:skiDialog.SelectedPath)))
            }
            """ : """
            $script:skiDialog = New-Object System.Windows.Forms.OpenFileDialog
            $script:skiDialog.Title = $env:SKI_DIALOG_TITLE
            $script:skiDialog.Filter = 'USMAP mapping (*.usmap)|*.usmap|All files (*.*)|*.*'
            $script:skiDialog.CheckFileExists = $true
            $start = $env:SKI_DIALOG_INITIAL
            if ($start -and (Test-Path -LiteralPath $start -PathType Leaf)) {
              $script:skiDialog.InitialDirectory = Split-Path -Parent $start
              $script:skiDialog.FileName = Split-Path -Leaf $start
            } elseif ($start) {
              $dir = if (Test-Path -LiteralPath $start -PathType Container) { $start } else { Split-Path -Parent $start }
              if ($dir -and (Test-Path -LiteralPath $dir -PathType Container)) { $script:skiDialog.InitialDirectory = $dir }
            }
            if (-not $script:skiDialog.InitialDirectory) { $script:skiDialog.InitialDirectory = $env:SKI_DIALOG_FALLBACK }
            if ($script:skiDialog.ShowDialog($script:skiOwner) -eq [System.Windows.Forms.DialogResult]::OK -and $script:skiDialog.FileName) {
              [Console]::Out.Write([Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($script:skiDialog.FileName)))
            }
            """;
        var script = pickerSetup + "\n" + dialogScript;
        var fallback = folder
            ? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
            : Directory.Exists(Path.Combine(AppContext.BaseDirectory, "mappings")) ? Path.Combine(AppContext.BaseDirectory, "mappings") : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var psi = new ProcessStartInfo("powershell.exe")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        psi.ArgumentList.Add("-NoProfile");
        psi.ArgumentList.Add("-STA");
        psi.ArgumentList.Add("-Command");
        psi.ArgumentList.Add(script);
        psi.Environment["SKI_DIALOG_TITLE"] = string.IsNullOrWhiteSpace(title) ? (folder ? "Select folder" : "Select file") : title;
        psi.Environment["SKI_DIALOG_INITIAL"] = CleanPath(initialPath);
        psi.Environment["SKI_DIALOG_FALLBACK"] = fallback ?? "";
        using var process = Process.Start(psi) ?? throw new InvalidOperationException("Could not open the picker.");
        var outputTask = process.StandardOutput.ReadToEndAsync();
        var errorTask = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        var output = (await outputTask).Trim();
        var error = (await errorTask).Trim();
        if (process.ExitCode != 0) throw new InvalidOperationException(string.IsNullOrWhiteSpace(error) ? "Could not open the picker." : error);
        return output.Length == 0 ? null : Encoding.UTF8.GetString(Convert.FromBase64String(output));
    }

    public static async Task<int> Run(AppConfig initial, List<string> args)
    {
        const string exportStream = "application/x-ndjson";
        var port = 5678;
        for (int i=0; i<args.Count; i++) if (args[i] == "--port" && i+1 < args.Count) port = int.Parse(args[++i]);
        if (port < 1 || port > 65535) throw new ArgumentException("Invalid port");
        while (port <= 65535) { try { var probe = new TcpListener(IPAddress.Loopback,port); probe.Start(); probe.Stop(); break; } catch (SocketException) { port++; } }
        if (port > 65535) throw new InvalidOperationException("No available port");
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = [] });
        builder.WebHost.UseUrls($"http://127.0.0.1:{port}");
        var app = builder.Build();
        var gate = new SemaphoreSlim(1,1);
        AppConfig config = initial;
        CatalogService? catalog = null;
        string? problem = null;
        StartupProgress? startup = new("preparing");
        void ReportStartup(string stage, int? percent = null) => Volatile.Write(ref startup, new(stage, percent));
        app.Use(async (ctx, next) => {
            var host = ctx.Request.Host.Host;
            if (host != "127.0.0.1" && host != "localhost") { ctx.Response.StatusCode = 403; return; }
            if (HttpMethods.IsPost(ctx.Request.Method)) {
                var origin = ctx.Request.Headers.Origin.ToString();
                if (origin.Length != 0 && (!Uri.TryCreate(origin,UriKind.Absolute,out var uri) || uri.Scheme != "http" || (uri.Host != "127.0.0.1" && uri.Host != "localhost") || uri.Port != port)) { ctx.Response.StatusCode = 403; return; }
                if (ctx.Request.ContentType?.StartsWith("application/json",StringComparison.OrdinalIgnoreCase) != true) { ctx.Response.StatusCode = 415; return; }
            }
            await next();
        });
        app.MapGet("/favicon.ico", () => Results.Stream(typeof(WebServer).Assembly.GetManifestResourceStream("DbdExtract.ski.ico")!, "image/x-icon"));
        app.MapGet("/", () => { using var stream = typeof(WebServer).Assembly.GetManifestResourceStream("DbdExtract.ui.html")!; using var reader = new StreamReader(stream); return Results.Content(reader.ReadToEnd(), "text/html; charset=utf-8"); });
        app.MapGet("/api/status", async (HttpContext ctx) => {
            ctx.Response.Headers.CacheControl = "no-store";
            if (Volatile.Read(ref startup) is { } progress)
                return Results.Ok(new { status = "loading", ready = false, progress });

            await gate.WaitAsync();
            try { return Results.Ok(new { status = catalog == null ? "error" : "ok", ready = catalog != null, error = problem, config = new { config.PaksDir, aesConfigured = !string.IsNullOrWhiteSpace(config.AesKey), usmapPath = config.UsmapPath, ueVersion = config.UeVersion.ToString() }, mountedFiles = catalog?.MountedFiles ?? 0, characterCount = catalog?.Characters.Count ?? 0, itemCount = catalog?.Items.Count ?? 0 }); }
            finally { gate.Release(); }
        });
        app.MapGet("/api/catalog", async () => { await gate.WaitAsync(); try { return catalog == null ? Results.Problem(problem, statusCode:503) : Results.Ok(new { characters = catalog.Characters, items = catalog.Items }); } finally { gate.Release(); } });
        app.MapGet("/api/icon", async (string path, HttpContext ctx) => { await gate.WaitAsync(); try { if (catalog == null) return Results.Problem(problem,statusCode:503); try { var bytes = catalog.RenderIconPng(path); ctx.Response.Headers.CacheControl = "public, max-age=86400"; return Results.File(bytes,"image/png"); } catch (Exception ex) { return Results.NotFound(new { error = ex.Message }); } } finally { gate.Release(); } });
        app.MapPost("/api/config", async (ConfigRequest r) => { await gate.WaitAsync(); try {
            EGame version;
            if (string.IsNullOrWhiteSpace(r.UeVersion)) version = config.UeVersion;
            else if (!Enum.TryParse<EGame>(r.UeVersion.Trim(), true, out version)) return Results.BadRequest(new { error = "Invalid UE version" });
            var paksDir = CleanPath(r.PaksDir);
            var candidate = new AppConfig { PaksDir = paksDir.Length == 0 ? config.PaksDir : paksDir, AesKey = string.IsNullOrWhiteSpace(r.AesKey) ? config.AesKey : r.AesKey.Trim(), UsmapPath = CleanPath(r.UsmapPath), UeVersion = version, UeVersionExplicit = true };
            CatalogService test; try {
                RequireMapping(candidate);
                test = new CatalogService(candidate);
            } catch (Exception ex) { return Results.BadRequest(new { error = ex.Message }); }
            var file = Path.Combine(AppContext.BaseDirectory,"dbd-extract.config.json");
            try { await File.WriteAllTextAsync(file,JsonConvert.SerializeObject(new { paksDir=candidate.PaksDir, aesKey=candidate.AesKey, usmapPath=candidate.UsmapPath, ueVersion=candidate.UeVersion.ToString() },Formatting.Indented)); } catch { test.Dispose(); throw; }
            catalog?.Dispose(); catalog=test; config=candidate; problem=null; return Results.Ok(new { status="ok" });
        } finally { gate.Release(); } });
        List<Resolved> ResolveSelection(string[]? ids)
        {
            var selected = (ids ?? []).Distinct(StringComparer.OrdinalIgnoreCase).Select(catalog!.Resolve).ToList();
            if (selected.Count == 0) throw new ArgumentException("Select at least one item");
            foreach (var group in selected.GroupBy(x => x.CharacterCode, StringComparer.OrdinalIgnoreCase))
                if (group.GroupBy(x => x.Category).Any(g => g.Count() > 1) || (group.Count() > 1 && group.Any(x => x.Category == "Outfit")))
                    throw new ArgumentException($"Conflicting skins for {group.Key}. Choose one outfit or one item per slot.");
            return selected;
        }
        app.MapPost("/api/resolve", async (SelectionRequest r) => { await gate.WaitAsync(); try {
            if (catalog == null) return Results.Problem(problem,statusCode:503);
            var resolved = ResolveSelection(r.ItemIds);
            return Results.Ok(new { items=resolved, copyText=string.Join("\n\n",resolved.Select(x=>x.CopyText)) });
        } catch (Exception ex) { return Results.BadRequest(new { error=ex.Message }); } finally { gate.Release(); } });
        app.MapPost("/api/extract", async (ExtractRequest r, HttpContext ctx) => {
            var stream = ctx.Request.GetTypedHeaders().Accept.Any(type => type.MediaType.Equals(exportStream, StringComparison.OrdinalIgnoreCase) && type.Quality != 0);
            async Task WriteEvent(object entry)
            {
                if (ctx.RequestAborted.IsCancellationRequested) return;
                try
                {
                    await ctx.Response.WriteAsync(System.Text.Json.JsonSerializer.Serialize(entry) + "\n", ctx.RequestAborted);
                    await ctx.Response.Body.FlushAsync(ctx.RequestAborted);
                }
                catch (OperationCanceledException) when (ctx.RequestAborted.IsCancellationRequested) { }
            }
            int completed = 0, total = 0;
            Task Report(string stage) => stream ? WriteEvent(new { type = "progress", stage, completed, total }) : Task.CompletedTask;

            await gate.WaitAsync(); try {
            if (catalog == null) return Results.Problem(problem,statusCode:503);
            if (stream)
            {
                ctx.Response.ContentType = exportStream;
                ctx.Response.Headers.CacheControl = "no-store";
                await Report("preparing");
            }
            var groups = ResolveSelection(r.ItemIds).GroupBy(x => x.CharacterCode, StringComparer.OrdinalIgnoreCase)
                .Select(items => new {
                    Items = items,
                    Meshes = items.SelectMany(x => x.Meshes).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
                    Materials = r.IncludeTextures != false ? items.SelectMany(x => x.Materials).Distinct(StringComparer.OrdinalIgnoreCase).ToArray() : []
                }).ToList();
            total = groups.Sum(group => group.Meshes.Length + group.Materials.Length + 1);
            var root = Path.GetFullPath(string.IsNullOrWhiteSpace(r.OutDir) ? Path.Combine(AppContext.BaseDirectory, "exports") : r.OutDir);
            var dir = root;
            if (string.IsNullOrWhiteSpace(r.OutDir) || (Directory.Exists(root) && Directory.EnumerateFileSystemEntries(root).Any()))
            {
                var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
                dir = Path.Combine(root, stamp);
                for (int i = 2; Path.Exists(dir); i++) dir = Path.Combine(root, $"{stamp}-{i}");
            }
            var allFiles = new List<string>();
            var manifestPaths = new List<string>();
            var allWarnings = new List<string>();
            var allErrors = new List<string>();
            var options=new ExportOptions(meshFormat:EMeshFormat.ActorX,naniteMeshFormat:ENaniteMeshFormat.NaniteOnly,meshQuality:EMeshQuality.Highest,texturePlatform:ETexturePlatform.DesktopMobile,textureFormat:ETextureFormat.Png,exportMaterials:r.IncludeTextures != false,exportMorphTargets:true,socketFormat:ESocketFormat.None);
            foreach (var job in groups)
            {
                var group = job.Items;
                var folder = $"{SafeFolderName(group.Key)}_{SafeFolderName(group.First().CharacterName)}";
                var target = groups.Count > 1 ? Path.Combine(dir, folder) : dir;
                Directory.CreateDirectory(target);
                var errors = new List<string>();
                foreach (var path in job.Meshes) {
                    await Report("mesh");
                    try {
                        var exports=catalog.Provider.LoadPackage(path).GetExports().ToList(); var obj=exports.FirstOrDefault(x=>x is USkeletalMesh or UStaticMesh) ?? throw new InvalidOperationException("Mesh not found");
                        var session=new ExportSession(); session.Add(obj); var results=await session.RunAsync(target,options); errors.AddRange(results.Where(x=>!x.Success).Select(x=>$"{x.ObjectPath}: {x.Error?.Message}"));
                        if (r.IncludeProps != false) await File.WriteAllTextAsync(Path.Combine(target,obj.Name+".props.json"),JsonConvert.SerializeObject(exports,Formatting.Indented),Encoding.UTF8);
                    } catch (Exception ex) { errors.Add($"{path}: {ex.Message}"); }
                    completed++;
                }
                foreach (var path in job.Materials) {
                    await Report("material");
                    try {
                        var material = catalog.Provider.LoadPackage(path).GetExports().OfType<UMaterialInterface>().FirstOrDefault() ?? throw new InvalidOperationException("Material not found");
                        var session = new ExportSession(); session.Add(material); var results = await session.RunAsync(target, options); errors.AddRange(results.Where(x=>!x.Success).Select(x=>$"{x.ObjectPath}: {x.Error?.Message}"));
                    } catch (Exception ex) { errors.Add($"{path}: {ex.Message}"); }
                    completed++;
                }
                await Report("manifest");
                foreach (var item in group.Where(x=>x.Meshes.Count==0)) errors.Add($"{item.ItemId}: no matching mesh");
                var warnings = group.Where(x => x.MatchMode is not ("item-db" or "blueprint" or "outfit-db") && System.Text.RegularExpressions.Regex.IsMatch(x.ItemId, @"^[^_]+_[a-zA-Z]+_?\d+_.+$") && x.Materials.Count == 0).Select(x => $"{x.ItemId}: variant material not found; exported mesh may use its default texture").Concat(group.SelectMany(x => x.MissingMaterialSlots)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
                var manifestFileName = group.Count() == 1 ? $"{SafeFolderName(group.First().ItemId)}.manifest.json" : $"{folder}_{group.Count()}items.manifest.json";
                var manifestPath = Path.Combine(target, manifestFileName);
                var files = Directory.GetFiles(target, "*", SearchOption.AllDirectories).OrderBy(x => x).ToArray();
                allFiles.AddRange(files);
                allWarnings.AddRange(warnings);
                allErrors.AddRange(errors);
                var psks = files.Where(f => f.EndsWith(".psk", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".pskx", StringComparison.OrdinalIgnoreCase)).ToArray();
                if (psks.Length == 0)
                {
                    if (errors.Count == 0) allErrors.Add($"{folder}: no matching mesh");
                    completed++;
                    continue;
                }
                string? ExportedPath(string asset, params string[] extensions)
                {
                    var relative = Path.ChangeExtension(asset.Replace('/', Path.DirectorySeparatorChar), null);
                    return extensions.Select(ext => Path.Combine(target, relative + ext))
                        .Where(f => files.Contains(f, StringComparer.OrdinalIgnoreCase))
                        .Select(f => Path.GetRelativePath(target, f).Replace('\\', '/')).FirstOrDefault();
                }
                var manifest = new {
                    schemaVersion = 2,
                    generatedAt = DateTimeOffset.Now, outDir = target,
                    character = group.Select(x=>new { code=x.CharacterCode, name=x.CharacterName }).Distinct().ToArray(),
                    selectedItems = group.Select(x=>new { itemId=x.ItemId, category=x.Category, matchMode=x.MatchMode, meshes=x.Meshes, materials=x.Materials, baseHeadIncluded=x.BaseHeadIncluded, materialOverrides=x.MaterialOverrides.Select(o=>new {
                        mesh=o.Mesh, pskFile=ExportedPath(o.Mesh, ".psk", ".pskx"),
                        slotIndex=o.SlotIndex, slotName=o.SlotName, defaultMaterial=o.DefaultMaterial, overrideMaterial=o.OverrideMaterial,
                        overrideMaterialJson=ExportedPath(o.OverrideMaterial ?? o.DefaultMaterial, ".json")
                    }) }),
                    exportedFiles = new { psk=psks, png=files.Where(f=>f.EndsWith(".png",StringComparison.OrdinalIgnoreCase)).ToArray(), json=files.Where(f=>f.EndsWith(".json",StringComparison.OrdinalIgnoreCase)).ToArray() },
                    note = "Use only the files listed in this manifest for the selected items. Other files in this folder may be from earlier exports. Asset matching uses file names and should be checked.", warnings, errors
                };
                await File.WriteAllTextAsync(manifestPath,JsonConvert.SerializeObject(manifest,Formatting.Indented),Encoding.UTF8);
                manifestPaths.Add(manifestPath);
                allFiles.Add(manifestPath);
                completed++;
            }
            var result = new { status=allErrors.Count==0 ? "ok" : "partial", outDir=dir, count=allFiles.Count, files=allFiles,
                manifestPath=manifestPaths.Count == 1 ? manifestPaths[0] : null, manifestPaths, warnings=allWarnings, errors=allErrors };
            if (!stream) return Results.Ok(result);
            await Report("finished");
            await WriteEvent(new { type = "result", result });
            return Results.Empty;
        } catch (Exception ex) {
            if (ctx.RequestAborted.IsCancellationRequested) return Results.Empty;
            if (!ctx.Response.HasStarted) return Results.BadRequest(new { error=ex.Message });
            await WriteEvent(new { type = "error", error = ex.Message });
            return Results.Empty;
        } finally { gate.Release(); } });
        app.MapPost("/api/open-folder", (FolderRequest r) => { if (string.IsNullOrWhiteSpace(r.Path) || !Directory.Exists(r.Path)) return Results.BadRequest(new { error="Folder does not exist" }); Process.Start(new ProcessStartInfo("explorer.exe",Path.GetFullPath(r.Path)) { UseShellExecute=true }); return Results.Ok(new { status="ok" }); });
        app.MapGet("/api/auto-detect", () => {
            try {
                var probe = Program.DetectSettings();
                var paks = !string.IsNullOrWhiteSpace(probe.PaksDir) && Directory.Exists(probe.PaksDir) ? probe.PaksDir : null;
                return Results.Ok(new { paksDir = paks, ueVersion = probe.UeVersion.ToString() });
            } catch (Exception ex) { return Results.BadRequest(new { error = ex.Message }); }
        });
        app.MapPost("/api/pick-folder", async (PickRequest r) => {
            try {
                var path = await PickPathAsync(r.InitialPath, r.Title, folder: true);
                return Results.Ok(new { status = path == null ? "cancelled" : "ok", path });
            } catch (Exception ex) { return Results.BadRequest(new { error = ex.Message }); }
        });
        app.MapPost("/api/pick-file", async (PickRequest r) => {
            try {
                var path = await PickPathAsync(r.InitialPath, r.Title, folder: false);
                return Results.Ok(new { status = path == null ? "cancelled" : "ok", path });
            } catch (Exception ex) { return Results.BadRequest(new { error = ex.Message }); }
        });
        app.MapPost("/api/latest-mapping", async () => {
            if (Interlocked.Exchange(ref latestMappingBusy, 1) == 1) return Results.Conflict(new { error = "The latest mapping is already downloading." });
            try {
                var dir = Path.Combine(AppContext.BaseDirectory, "mappings");
                Directory.CreateDirectory(dir);
                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
                http.DefaultRequestHeaders.UserAgent.ParseAdd("dbd-extract/1.0");
                var indexUrl = Environment.GetEnvironmentVariable("SKI_MAPPING_INDEX_URL") ?? Program.DefaultMappingUrl; // shortcut: env hook for offline failure tests; drop when a real settings field exists
                var index = JObject.Parse(await http.GetStringAsync(indexUrl));
                var entry = index["latest"] ?? throw new InvalidOperationException("The mapping index has no 'latest' entry.");
                var url = entry["url"]?.ToString() ?? "";
                var fileName = Path.GetFileName(entry["fileName"]?.ToString() ?? "");
                if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && !(uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback))) throw new InvalidOperationException("The mapping index has an invalid url.");
                if (!fileName.EndsWith(".usmap", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("The mapping index has an invalid fileName.");
                var bytes = await http.GetByteArrayAsync(uri);
                _ = new UsmapParser(bytes, fileName, StringComparer.OrdinalIgnoreCase); // same usmap parser the app loads mappings with; throws on a broken payload
                var dest = Path.Combine(dir, fileName);
                if (File.Exists(dest) && !File.ReadAllBytes(dest).AsSpan().SequenceEqual(bytes))
                    dest = Path.Combine(dir, Path.GetFileNameWithoutExtension(fileName) + "-" + Convert.ToHexString(SHA256.HashData(bytes))[..8].ToLowerInvariant() + ".usmap"); // keep a same-name mapping that may still be in use until the user saves
                if (!File.Exists(dest)) {
                    var temp = Path.Combine(dir, ".download-" + fileName);
                    try { await File.WriteAllBytesAsync(temp, bytes); File.Move(temp, dest); }
                    finally { if (File.Exists(temp)) File.Delete(temp); }
                }
                var match = Regex.Match(fileName, @"^DBD-(?<version>[0-9.]+)(?<ptb>_PTB)?\.usmap$", RegexOptions.IgnoreCase);
                var version = match.Success ? match.Groups["version"].Value : Path.GetFileNameWithoutExtension(fileName);
                return Results.Ok(new { status = "ok", version, ptb = match.Success && match.Groups["ptb"].Success, fileName = Path.GetFileName(dest), path = dest, bytes = bytes.Length });
            } catch (Exception ex) { return Results.BadRequest(new { error = ex.Message }); }
            finally { Volatile.Write(ref latestMappingBusy, 0); }
        });
        await gate.WaitAsync();
        await app.StartAsync();
        var address=$"http://127.0.0.1:{port}/"; Console.WriteLine($"SKI Skin Picker: {address}");
        if (!args.Contains("--no-browser")) { try { Process.Start(new ProcessStartInfo(address) { UseShellExecute=true }); } catch (Exception ex) { Console.Error.WriteLine(ex.Message); } }
        var initialLoad = Task.Run(async () => {
            try
            {
                ReportStartup("mapping");
                RequireMapping(config);
                catalog = new CatalogService(config, ReportStartup);
            }
            catch (Exception ex) { problem = ex.Message; Console.Error.WriteLine(ex.Message); }
            finally
            {
                Volatile.Write(ref startup, null);
                gate.Release();
            }
        });
        await app.WaitForShutdownAsync();
        await initialLoad;
        catalog?.Dispose();
        return 0;
    }
}
