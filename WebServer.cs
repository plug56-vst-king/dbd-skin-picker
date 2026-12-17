using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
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
internal record StartupProgress(string Stage, int? Percent = null);

internal static class WebServer
{
    private static string SafeFolderName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var safe = new string(name.Select(c => invalid.Contains(c) || char.IsControl(c) ? '_' : c).ToArray()).Trim().TrimEnd('.');
        return string.IsNullOrEmpty(safe) ? "Unknown" : safe;
    }
    private static async Task<string> DownloadLatestUsmapAsync(string? endpointUrl, int timeoutSec)
    {
        using var http = new HttpClient();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSec));
        http.DefaultRequestHeaders.UserAgent.ParseAdd("dbd-extract/1.0");
        var index = JObject.Parse(await http.GetStringAsync(endpointUrl ?? "https://masusder.github.io/FModel-DbdMappings/index.json", timeout.Token));
        var entry = index["latest"] ?? throw new InvalidOperationException("Latest mapping not found");
        var mapUrl = (string?)entry["url"] ?? throw new InvalidOperationException("Missing mapping URL");
        var filename = Path.GetFileName((string?)entry["fileName"] ?? "latest.usmap");
        var data = await http.GetByteArrayAsync(mapUrl, timeout.Token);
        var dir = Path.Combine(AppContext.BaseDirectory, "mappings"); Directory.CreateDirectory(dir);
        var dest = Path.Combine(dir, filename); await File.WriteAllBytesAsync(dest, data, timeout.Token);
        return dest;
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
        void Reload(Action<string, int?>? reportProgress = null) { catalog?.Dispose(); catalog = null; try { catalog = new CatalogService(config, reportProgress); problem = null; } catch (Exception ex) { problem = ex.Message; Console.Error.WriteLine(ex); } }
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
            try { return Results.Ok(new { status = catalog == null ? "error" : "ok", ready = catalog != null, error = problem, config = new { config.PaksDir, aesConfigured = !string.IsNullOrWhiteSpace(config.AesKey), config.UsmapPath, ueVersion = config.UeVersion.ToString() }, mountedFiles = catalog?.MountedFiles ?? 0, characterCount = catalog?.Characters.Count ?? 0, itemCount = catalog?.Items.Count ?? 0 }); }
            finally { gate.Release(); }
        });
        app.MapGet("/api/catalog", async () => { await gate.WaitAsync(); try { return catalog == null ? Results.Problem(problem, statusCode:503) : Results.Ok(new { characters = catalog.Characters, items = catalog.Items }); } finally { gate.Release(); } });
        app.MapGet("/api/icon", async (string path, HttpContext ctx) => { await gate.WaitAsync(); try { if (catalog == null) return Results.Problem(problem,statusCode:503); try { var bytes = catalog.RenderIconPng(path); ctx.Response.Headers.CacheControl = "public, max-age=86400"; return Results.File(bytes,"image/png"); } catch (Exception ex) { return Results.NotFound(new { error = ex.Message }); } } finally { gate.Release(); } });
        app.MapPost("/api/config", async (ConfigRequest r) => { await gate.WaitAsync(); try {
            if (!Enum.TryParse<EGame>(r.UeVersion,true,out var version)) return Results.BadRequest(new { error = "Invalid UE version" });
            var candidate = new AppConfig { PaksDir = r.PaksDir, AesKey = string.IsNullOrWhiteSpace(r.AesKey) ? config.AesKey : r.AesKey, UsmapPath = r.UsmapPath, UeVersion = version, UeVersionExplicit = true };
            CatalogService test; try { test = new CatalogService(candidate); } catch (Exception ex) { return Results.BadRequest(new { error = ex.Message }); }
            var file = Path.Combine(AppContext.BaseDirectory,"dbd-extract.config.json");
            try { await File.WriteAllTextAsync(file,JsonConvert.SerializeObject(new { paksDir=candidate.PaksDir, aesKey=candidate.AesKey, usmapPath=candidate.UsmapPath, ueVersion=candidate.UeVersion.ToString() },Formatting.Indented)); } catch { test.Dispose(); throw; }
            catalog?.Dispose(); catalog=test; config=candidate; problem=null; return Results.Ok(new { status="ok" });
        } finally { gate.Release(); } });
        app.MapPost("/api/sync-map", async () => { await gate.WaitAsync(); try {
            var dest = await DownloadLatestUsmapAsync(config.MappingEndpointUrl, 60); config.UsmapPath = dest;
            await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory,"dbd-extract.config.json"),JsonConvert.SerializeObject(new { paksDir=config.PaksDir, aesKey=config.AesKey, usmapPath=dest, ueVersion=config.UeVersion.ToString() },Formatting.Indented));
            if (!string.IsNullOrWhiteSpace(config.PaksDir)) Reload();
            return Results.Ok(new { status=string.IsNullOrWhiteSpace(config.PaksDir) || catalog != null ? "ok" : "error", usmapPath=dest, loaded=catalog != null, error=string.IsNullOrWhiteSpace(config.PaksDir) ? null : problem });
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
        await gate.WaitAsync();
        await app.StartAsync();
        var address=$"http://127.0.0.1:{port}/"; Console.WriteLine($"SKI Skin Picker: {address}");
        if (!args.Contains("--no-browser")) { try { Process.Start(new ProcessStartInfo(address) { UseShellExecute=true }); } catch (Exception ex) { Console.Error.WriteLine(ex.Message); } }
        var initialLoad = Task.Run(async () => {
            try
            {
                if (string.IsNullOrWhiteSpace(config.UsmapPath) || !File.Exists(config.UsmapPath))
                {
                    ReportStartup("mapping");
                    try { config.UsmapPath = await DownloadLatestUsmapAsync(config.MappingEndpointUrl, 15); }
                    catch (Exception ex) { Console.Error.WriteLine($"Mapping auto-sync: {ex.Message}"); }
                }
                Reload(ReportStartup);
            }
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
