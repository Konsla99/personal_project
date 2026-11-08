using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;

namespace AutoResume.Launcher;

internal sealed class LocalAppHost : IDisposable
{
    public const string AppUrl = "http://localhost:4173";
    private const string AutoResumeTitle = "<title>AutoResume";
    private readonly string _contentRoot = AppContext.BaseDirectory;
    private WebApplication? _application;

    public async Task<bool> StartOrAttachAsync()
    {
        if (await IsExistingAutoResumeAsync()) return false;

        var webRoot = Path.Combine(_contentRoot, "wwwroot");
        if (!File.Exists(Path.Combine(webRoot, "index.html")))
            throw new InvalidOperationException("실행 파일 옆에 wwwroot가 없습니다. 프로젝트에서 npm run build를 실행해 launcher 패키지를 다시 만드세요.");

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(LocalAppHost).Assembly.FullName,
            ContentRootPath = _contentRoot,
            WebRootPath = webRoot,
            Args = [],
        });
        builder.WebHost.UseUrls(AppUrl);
        builder.Logging.ClearProviders();

        var application = builder.Build();
        ConfigureRoutes(application, FindProjectRoot());
        await application.StartAsync();
        _application = application;
        return true;
    }

    public async Task StopAsync()
    {
        if (_application is null) return;
        await _application.StopAsync();
        await _application.DisposeAsync();
        _application = null;
    }

    public void Dispose()
    {
        if (_application is null) return;
        _application.StopAsync().GetAwaiter().GetResult();
        _application.DisposeAsync().AsTask().GetAwaiter().GetResult();
        _application = null;
    }

    private static async Task<bool> IsExistingAutoResumeAsync()
    {
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(1) };
            using var response = await client.GetAsync(AppUrl);
            if (response.StatusCode != HttpStatusCode.OK) return false;
            var html = await response.Content.ReadAsStringAsync();
            return html.Contains(AutoResumeTitle, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private static void ConfigureRoutes(WebApplication application, string configRoot)
    {
        application.UseDefaultFiles();
        application.UseStaticFiles();

        application.MapGet("/__autoresume/sources", async context =>
        {
            SetJsonHeaders(context);
            if (!IsAllowedLocalRequest(context.Request))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsync("Local AutoResume origin required.");
                return;
            }

            var configPath = Path.Combine(configRoot, "autoresume.local.json");
            var sources = ReadSources(configPath);
            if (sources.Count == 0)
            {
                await WriteSourceErrorAsync(context, "지정된 Markdown 자료가 없습니다. 앱에서 각 파일을 직접 선택해 주세요.");
                return;
            }

            try
            {
                var rows = await Task.WhenAll(sources.Select(async source =>
                {
                    var info = new FileInfo(source.FilePath);
                    if (!info.Exists) throw new FileNotFoundException("Markdown source is missing.");
                    var text = await File.ReadAllTextAsync(source.FilePath);
                    return new
                    {
                        sourceLabel = source.SourceLabel,
                        fileName = info.Name,
                        lastModified = new DateTimeOffset(info.LastWriteTimeUtc).ToUnixTimeMilliseconds(),
                        text,
                    };
                }));
                context.Response.StatusCode = StatusCodes.Status200OK;
                await context.Response.WriteAsync(JsonSerializer.Serialize(rows));
            }
            catch
            {
                await WriteSourceErrorAsync(context, "지정된 Markdown 파일을 읽지 못했습니다. 앱에서 각 파일을 직접 선택해 주세요.");
            }
        });

        application.MapGet("/__autoresume/site-urls", async context =>
        {
            SetJsonHeaders(context);
            if (!IsAllowedLocalRequest(context.Request))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsync("Local AutoResume origin required.");
                return;
            }

            var siteUrls = ReadSiteUrls(Path.Combine(configRoot, "site-urls.local.json"));
            context.Response.StatusCode = StatusCodes.Status200OK;
            await context.Response.WriteAsync(JsonSerializer.Serialize(siteUrls));
        });

        application.MapFallbackToFile("index.html");
    }

    private static bool IsAllowedLocalRequest(HttpRequest request)
    {
        if (!string.Equals(request.Host.Host, "localhost", StringComparison.OrdinalIgnoreCase) || request.Host.Port != 4173)
            return false;
        var origin = request.Headers.Origin.ToString();
        return string.IsNullOrEmpty(origin) || string.Equals(origin, AppUrl, StringComparison.OrdinalIgnoreCase);
    }

    private static void SetJsonHeaders(HttpContext context)
    {
        context.Response.ContentType = "application/json; charset=utf-8";
        context.Response.Headers.CacheControl = "no-store, max-age=0";
        context.Response.Headers.XContentTypeOptions = "nosniff";
    }

    private static async Task WriteSourceErrorAsync(HttpContext context, string message)
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        await context.Response.WriteAsync(JsonSerializer.Serialize(new { error = message }));
    }

    private static List<ConfiguredSource> ReadSources(string configPath)
    {
        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(configPath));
            if (!document.RootElement.TryGetProperty("sources", out var sourcesElement) || sourcesElement.ValueKind != JsonValueKind.Array)
                return [];

            var root = Path.GetDirectoryName(configPath) ?? AppContext.BaseDirectory;
            return sourcesElement.EnumerateArray().Select(element =>
            {
                if (element.ValueKind != JsonValueKind.Object ||
                    !element.TryGetProperty("sourceLabel", out var labelElement) || labelElement.ValueKind != JsonValueKind.String ||
                    !element.TryGetProperty("filePath", out var pathElement) || pathElement.ValueKind != JsonValueKind.String)
                    return null;

                var label = labelElement.GetString()?.Trim();
                var rawPath = pathElement.GetString()?.Trim();
                if (string.IsNullOrEmpty(label) || label.Length > 120 || string.IsNullOrEmpty(rawPath) ||
                    !string.Equals(Path.GetExtension(rawPath), ".md", StringComparison.OrdinalIgnoreCase))
                    return null;

                var fullPath = Path.IsPathRooted(rawPath) ? rawPath : Path.GetFullPath(Path.Combine(root, rawPath));
                return new ConfiguredSource(label, fullPath);
            }).Where(source => source is not null).Select(source => source!).ToList();
        }
        catch
        {
            return [];
        }
    }

    private static Dictionary<string, string> ReadSiteUrls(string configPath)
    {
        var siteHosts = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["jobkorea"] = "www.jobkorea.co.kr",
            ["saramin"] = "www.saramin.co.kr",
            ["catch"] = "www.catch.co.kr",
            ["remember"] = "profile.rememberapp.co.kr",
            ["wanted"] = "www.wanted.co.kr",
        };
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(configPath));
            if (document.RootElement.ValueKind != JsonValueKind.Object) return result;
            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (!siteHosts.TryGetValue(property.Name, out var expectedHost) || property.Value.ValueKind != JsonValueKind.String) continue;
                var value = property.Value.GetString();
                if (Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps &&
                    string.Equals(uri.Host, expectedHost, StringComparison.OrdinalIgnoreCase))
                    result[property.Name] = uri.AbsoluteUri;
            }
        }
        catch
        {
            // A missing or invalid private file only removes optional URL defaults.
        }
        return result;
    }

    private static string FindProjectRoot()
    {
        DirectoryInfo? current = new(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "package.json")) && File.Exists(Path.Combine(current.FullName, "vite.config.ts")))
                return current.FullName;
            current = current.Parent;
        }
        return AppContext.BaseDirectory;
    }

    private sealed record ConfiguredSource(string SourceLabel, string FilePath);
}
