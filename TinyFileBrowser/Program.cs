using System.Net;
using System.Text;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseHttpsRedirection();

app.Use(async (context, next) =>
{
    if (!context.Request.Path.StartsWithSegments(""))
    {
        await next();
        return;
    }

    var authorization = context.Request.Headers.Authorization.ToString();

    if (!authorization.StartsWith("Basic ", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.Headers.WWWAuthenticate = "Basic realm=\"File browser\"";
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return;
    }

    // valida username/password qui

    await next();
});

var contentTypeProvider = new FileExtensionContentTypeProvider();
//contentTypeProvider.Mappings[".dll"] = "application/octet-stream";

// 2. Expose the specific directory using UseFileServer (includes browsing)
app.UseFileServer(new FileServerOptions
{
    //FileProvider = new PhysicalFileProvider(Path.Combine(builder.Environment.ContentRootPath, "bin")),
    FileProvider = new PhysicalFileProvider(@"D:\"),
    RequestPath = "",
    EnableDirectoryBrowsing = true,
    DirectoryBrowserOptions =
    {
        Formatter = new CustomDirectoryFormatter()
    },
    StaticFileOptions =
    {
        //ContentTypeProvider = contentTypeProvider,
        ServeUnknownFileTypes = true,
        //OnPrepareResponse = context =>
        //{
        //    if (Path.GetExtension(context.File.Name).Equals(".dll", StringComparison.OrdinalIgnoreCase))
        //    {
        //        context.Context.Response.Headers.ContentDisposition = $"attachment; filename=\"{context.File.Name}\"";
        //    }
        //}
    }
});

app.Run();

public class CustomDirectoryFormatter : IDirectoryFormatter
{
    public async Task GenerateContentAsync(HttpContext context, IEnumerable<IFileInfo> contents)
    {
        var currentPath = context.Request.Path.Value?.TrimEnd('/') ?? string.Empty;
        var currentFolderName = Path.GetFileName(currentPath);
        if (string.IsNullOrWhiteSpace(currentFolderName))
        {
            currentFolderName = "/";
        }

        var hasParentFolder = currentPath.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Length > 0;
        var html = new StringBuilder();
        html.Append($"""
            <!doctype html>
            <html lang="en">
            <head>
                <meta charset="utf-8">
                <meta name="viewport" content="width=device-width, initial-scale=1">
                <title>{WebUtility.HtmlEncode(currentFolderName)}</title>
                <link href="https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/css/bootstrap.min.css" rel="stylesheet">
            </head>
            <body class="bg-body-tertiary">
                <main class="container py-5">
                    <div class="card border-0 shadow-sm">
                        <div class="card-body p-4">
                            <div class="d-flex align-items-center justify-content-between gap-3 mb-4">
                                <div>
                                    <p class="text-secondary mb-1">Current folder</p>
                                    <h1 class="h3 mb-0">📁 {WebUtility.HtmlEncode(currentFolderName)}</h1>
                                </div>
                            </div>
                            <div class="table-responsive">
                                <table class="table table-hover align-middle mb-0">
                                    <thead>
                                        <tr>
                                            <th scope="col">Name</th>
                                            <th scope="col" class="text-end">Size</th>
                                            <th scope="col">Last modified</th>
                                        </tr>
                                    </thead>
                                    <tbody>
            """);

        if (hasParentFolder)
        {
            html.Append("""
                                        <tr>
                                            <td><a class="link-primary text-decoration-none fw-semibold" href="../">⬆️ ..</a></td>
                                            <td class="text-end text-secondary"></td>
                                            <td class="text-secondary"></td>
                                        </tr>
                """);
        }

        foreach (var item in contents.OrderByDescending(item => item.IsDirectory).ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase))
        {
            var encodedName = WebUtility.HtmlEncode(item.Name);
            var encodedUrl = Uri.EscapeDataString(item.Name);
            var href = item.IsDirectory ? $"./{encodedUrl}/" : $"./{encodedUrl}";
            var size = item.IsDirectory ? string.Empty : FormatFileSize(item.Length);
            var lastModified = item.LastModified == DateTimeOffset.MinValue ? string.Empty : item.LastModified.LocalDateTime.ToString("yyyy-MM-dd HH:mm");
            var emoji = GetEmoji(item);

            html.Append($"""
                                        <tr>
                                            <td><a class="link-primary text-decoration-none fw-semibold" href="{href}">{emoji} {encodedName}</a></td>
                                            <td class="text-end text-secondary">{size}</td>
                                            <td class="text-secondary">{lastModified}</td>
                                        </tr>
                """);
        }

        html.Append("""
                                    </tbody>
                                </table>
                            </div>
                        </div>
                    </div>
                </main>
            </body>
            </html>
            """);

        var response = context.Response;
        response.ContentType = "text/html; charset=utf-8";
        await response.WriteAsync(html.ToString(), context.RequestAborted);
    }

    private static string FormatFileSize(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        var size = (double)bytes;
        var unitIndex = 0;

        while (size >= 1024 && unitIndex < units.Length - 1)
        {
            size /= 1024;
            unitIndex++;
        }

        return unitIndex == 0 ? $"{bytes} {units[unitIndex]}" : $"{size:0.#} {units[unitIndex]}";
    }

    private static string GetEmoji(IFileInfo item)
    {
        if (item.IsDirectory)
        {
            return "📁";
        }

        return Path.GetExtension(item.Name).ToLowerInvariant() switch
        {
            ".txt" or ".log" or ".md" => "📄",
            ".pdf" => "📕",
            ".doc" or ".docx" => "📝",
            ".xls" or ".xlsx" or ".csv" => "📊",
            ".ppt" or ".pptx" => "📽️",
            ".zip" or ".rar" or ".7z" or ".tar" or ".gz" => "🗜️",
            ".jpg" or ".jpeg" or ".png" or ".gif" or ".webp" or ".svg" => "🖼️",
            ".mp3" or ".wav" or ".flac" => "🎵",
            ".mp4" or ".avi" or ".mkv" or ".mov" => "🎬",
            ".cs" or ".js" or ".ts" or ".html" or ".css" or ".json" or ".xml" => "💻",
            ".dll" or ".exe" => "⚙️",
            _ => "📦"
        };
    }
}