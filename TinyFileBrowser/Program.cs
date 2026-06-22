using System.Collections;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseHttpsRedirection();

app.Use(async (context, next) =>
{
    var authorization = context.Request.Headers.Authorization.ToString();

    if (!TryGetBasicCredentials(authorization, out var userName, out var password) ||
        (userName != password))
    {
        context.Response.Headers.WWWAuthenticate = "Basic realm=\"File browser\"";
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;

        return;
    }

    await next();

    static bool TryGetBasicCredentials(string authorization, out string? userName, out string? password)
    {
        userName = null;
        password = null;

        var basicAuthorizationHeaderRegex = new Regex(@"Basic (.*)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
        if (!basicAuthorizationHeaderRegex.IsMatch(authorization))
        {
            return false;
        }

        string[] values;
        try
        {
            values = Encoding.UTF8.GetString(Convert.FromBase64String(basicAuthorizationHeaderRegex.Replace(authorization, "$1"))).Split(':', count: 2);
        }
        catch (FormatException)
        {
            return false;
        }

        userName = values.ElementAtOrDefault(0);
        password = values.ElementAtOrDefault(1);

        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
        {
            return false;
        }

        return true;
    }
});

//var contentTypeProvider = new FileExtensionContentTypeProvider();
//contentTypeProvider.Mappings[".yml"] = "text/plain; charset=utf-8";
//contentTypeProvider.Mappings[".yaml"] = "text/plain; charset=utf-8";

// 2. Expose the specific directory using UseFileServer (includes browsing)
app.UseFileServer(new FileServerOptions
{
    //FileProvider = new PhysicalFileProvider(Path.Combine(builder.Environment.ContentRootPath, "bin")),
    FileProvider = new PhysicalFileProvider(@"D:\Archive"),
    //FileProvider = new PdfOnlyFileProvider(new PhysicalFileProvider(@"D:\Archive")),
    RequestPath = string.Empty,
    EnableDirectoryBrowsing = true,
    EnableDefaultFiles = false,
    DirectoryBrowserOptions =
    {
        Formatter = new CustomDirectoryFormatter2()
    },
    StaticFileOptions =
    {
        //ContentTypeProvider = contentTypeProvider,
        ServeUnknownFileTypes = true,
        //OnPrepareResponse = context =>
        //{
        //    //var extension = Path.GetExtension(context.File.Name);
        //    //if (string.Equals(extension, ".yml", StringComparison.OrdinalIgnoreCase) ||  string.Equals(extension, ".yaml", StringComparison.OrdinalIgnoreCase))
        //    //{
        //    //    context.Context.Response.Headers.ContentDisposition = $"inline; filename=\"{context.File.Name}\"";
        //    //}
        //}
    }
});

app.Run();

public class CustomDirectoryFormatter : IDirectoryFormatter
{
    public async Task GenerateContentAsync(HttpContext context, IEnumerable<IFileInfo> contents)
    {
        var html = new StringBuilder();

        html.Append("<h1>Browse the Catalogue</h1>");
        html.Append("<ul>");

        foreach (var item in contents)
        {
            html.AppendLine($"""
                <li>
                    <a href="{item.Name}">{item.Name}</a>
                </li>
                """);
        }

        html.Append("</ul>");

        var response = context.Response;
        response.ContentType = "text/html; charset=utf-8";

        await response.WriteAsync(html.ToString());
    }
}

public class CustomDirectoryFormatter2 : IDirectoryFormatter
{
    private static readonly StringComparer fileNameComparer = StringComparer.Create(CultureInfo.InvariantCulture, CompareOptions.IgnoreCase | CompareOptions.NumericOrdering);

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
        html.Append($$"""
            <!doctype html>
            <html lang="en">
            <head>
                <meta charset="utf-8">
                <meta name="viewport" content="width=device-width, initial-scale=1">
                <title>{{WebUtility.HtmlEncode(currentFolderName)}}</title>
                <link href="https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/css/bootstrap.min.css" rel="stylesheet">
                <style>
                    body { background-color: #ffffff; }
                    .file-list { border: 1px solid #d0d7de; border-radius: .375rem; overflow: hidden; }
                    .file-list table { margin-bottom: 0; }
                    .file-list thead th { background-color: #f6f8fa; border-bottom: 1px solid #d0d7de; color: #24292f; font-weight: 600; }
                    .file-list tbody tr:not(:last-child) { border-bottom: 1px solid #d0d7de; }
                    .file-list tbody tr:hover { background-color: #f6f8fa; }
                    .file-list th, .file-list td { padding: .75rem 1rem; }
                    .file-list .size-column { width: 1%; white-space: nowrap; }
                    .file-list .modified-column { width: 1%; white-space: nowrap; text-align: right; }
                    .file-list a { color: #24292f; font-weight: 400; text-decoration: none; }
                    .file-list a:hover { color: #0969da; text-decoration: none; }
                    .file-list a:hover .file-name { text-decoration: underline; }
                </style>
            </head>
            <body>
                <main class="container py-5">
                    <div class="mb-4">
                        <p class="text-secondary mb-1">Current folder</p>
                        <h1 class="h3 mb-0">📂 {{WebUtility.HtmlEncode(currentFolderName)}}</h1>
                    </div>
                    <div class="file-list table-responsive">
                        <table class="table align-middle">
                            <thead>
                                <tr>
                                    <th scope="col">Name</th>
                                    <th scope="col" class="size-column text-end">Size</th>
                                    <th scope="col" class="modified-column">Last modified</th>
                                </tr>
                            </thead>
                            <tbody>
            """);

        if (hasParentFolder)
        {
            html.Append("""
                                <tr>
                                    <td><a href="../">⬆️ <span class="file-name">..</span></a></td>
                                    <td class="size-column text-end text-secondary"></td>
                                    <td class="modified-column text-secondary"></td>
                                </tr>
                """);
        }

        foreach (var item in contents.OrderByDescending(item => item.IsDirectory).ThenBy(item => item.Name, fileNameComparer))
        {
            var encodedName = WebUtility.HtmlEncode(item.Name);
            var encodedUrl = Uri.EscapeDataString(item.Name);
            var href = item.IsDirectory ? $"./{encodedUrl}/" : $"./{encodedUrl}";
            var size = item.IsDirectory ? string.Empty : FormatFileSize(item.Length);
            var lastModified = item.LastModified == DateTimeOffset.MinValue ? string.Empty : item.LastModified.LocalDateTime.ToString("yyyy-MM-dd HH:mm");
            var emoji = GetEmoji(item);

            html.Append($"""
                                <tr>
                                    <td><a href="{href}">{emoji} <span class="file-name">{encodedName}</span></a></td>
                                    <td class="size-column text-end text-secondary">{size}</td>
                                    <td class="modified-column text-secondary">{lastModified}</td>
                                </tr>
                """);
        }

        html.Append("""
                            </tbody>
                        </table>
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
            ".zip" or ".rar" or ".7z" or ".tar" or ".gz" => "📦",
            ".jpg" or ".jpeg" or ".png" or ".gif" or ".webp" or ".svg" => "🖼️",
            ".mp3" or ".wav" or ".flac" => "🎵",
            ".mp4" or ".avi" or ".mkv" or ".mov" => "🎬",
            ".html" or ".css" or ".js" or ".ts" => "🌐",
            ".json" or ".xml" or ".config" or ".yaml" or ".yml" => "🔣",
            ".cs" or ".csproj" or ".sln" or ".props" or ".targets" => "🧩",
            ".dll" or ".exe" => "⚙️",
            _ => "📑"
        };
    }
}

public sealed class PdfOnlyFileProvider(IFileProvider inner) : IFileProvider
{
    public IDirectoryContents GetDirectoryContents(string subpath)
    {
        var contents = inner.GetDirectoryContents(subpath);

        return contents.Exists ? new FilteredDirectoryContents(contents) : contents;
    }

    public IFileInfo GetFileInfo(string subpath)
    {
        var fileInfo = inner.GetFileInfo(subpath);

        if (!fileInfo.Exists || fileInfo.IsDirectory)
        {
            return fileInfo;
        }

        return string.Equals(Path.GetExtension(fileInfo.Name), ".pdf", StringComparison.OrdinalIgnoreCase)
            ? fileInfo : new NotFoundFileInfo(fileInfo.Name);
    }

    public IChangeToken Watch(string filter) => inner.Watch(filter);

    private sealed class FilteredDirectoryContents(IDirectoryContents inner) : IDirectoryContents
    {
        public bool Exists => inner.Exists;

        public IEnumerator<IFileInfo> GetEnumerator()
            => inner.Where(file => file.IsDirectory || string.Equals(Path.GetExtension(file.Name), ".pdf", StringComparison.OrdinalIgnoreCase)).GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}