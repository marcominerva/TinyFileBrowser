using System.Collections;
using System.Globalization;
using System.Net;
using System.Net.Mime;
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

var contentTypeProvider = new FileExtensionContentTypeProvider();
contentTypeProvider.Mappings[".cs"] = "text/plain; charset=utf-8";
contentTypeProvider.Mappings[".vb"] = "text/plain; charset=utf-8";
contentTypeProvider.Mappings[".yml"] = "text/plain; charset=utf-8";
contentTypeProvider.Mappings[".yaml"] = "text/plain; charset=utf-8";

var fileBrowserRootPath = @"D:\Archive";

app.UseFileServer(new FileServerOptions
{
    //FileProvider = new PhysicalFileProvider(Path.Combine(builder.Environment.ContentRootPath, "bin")),
    FileProvider = new PhysicalFileProvider(fileBrowserRootPath),
    //FileProvider = new PdfOnlyFileProvider(new PhysicalFileProvider(fileBrowserRootPath),
    RequestPath = string.Empty,
    EnableDirectoryBrowsing = true,
    EnableDefaultFiles = false,
    DirectoryBrowserOptions =
    {
        Formatter = new CustomDirectoryFormatter2()
    },
    StaticFileOptions =
    {
        ContentTypeProvider = contentTypeProvider,
        ServeUnknownFileTypes = true,
        DefaultContentType = MediaTypeNames.Application.Octet,
        OnPrepareResponse = context =>
        {
            var headers = context.Context.Response.Headers;

            headers.CacheControl = "no-store, no-cache, max-age=0, must-revalidate";
            headers.Pragma = "no-cache";
            headers.Expires = "0";

            //headers.ContentDisposition = $"attachment; filename=\"{context.File.Name}\"";

            //var extension = Path.GetExtension(context.File.Name);
            //if (string.Equals(extension, ".yml", StringComparison.OrdinalIgnoreCase) ||  string.Equals(extension, ".yaml", StringComparison.OrdinalIgnoreCase))
            //{
            //    headers.ContentDisposition = $"inline; filename=\"{context.File.Name}\"";
            //}
        }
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
                <link href="https://cdn.jsdelivr.net/npm/bootstrap@5.3.8/dist/css/bootstrap.min.css" rel="stylesheet">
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

public class CustomDirectoryFormatter3(string rootPath) : IDirectoryFormatter
{
    private static readonly StringComparer fileNameComparer = StringComparer.Create(CultureInfo.InvariantCulture, CompareOptions.IgnoreCase | CompareOptions.NumericOrdering);
    private readonly DirectoryInfo rootDirectory = new(rootPath);

    public async Task GenerateContentAsync(HttpContext context, IEnumerable<IFileInfo> contents)
    {
        var currentPath = context.Request.Path.Value?.TrimEnd('/') ?? string.Empty;
        var currentRelativePath = context.Request.Path.Value?.Trim('/').Replace('/', Path.DirectorySeparatorChar) ?? string.Empty;
        var currentFolderName = Path.GetFileName(currentPath);
        if (string.IsNullOrWhiteSpace(currentFolderName))
        {
            currentFolderName = "My Computer";
        }

        var items = contents.OrderByDescending(item => item.IsDirectory).ThenBy(item => item.Name, fileNameComparer).ToArray();
        var html = new StringBuilder();

        html.Append($$"""
            <!doctype html>
            <html lang="en">
            <head>
                <meta charset="utf-8">
                <meta name="viewport" content="width=device-width, initial-scale=1">
                <title>Exploring - {{WebUtility.HtmlEncode(currentFolderName)}}</title>
                <link rel="stylesheet" href="https://unpkg.com/98.css">
                <style>
                    *, *::before, *::after { font-family: Arial, sans-serif !important; }
                    html, body { height: 100%; }
                    body { margin: 0; background: #008080; font-family: Arial, sans-serif; font-size: 14px; overflow: hidden; }
                    button, input, label, option, select, table, textarea, ul.tree-view { font-family: Arial, sans-serif; font-size: 14px; }
                    .desktop { height: 100%; padding: 24px 8px; box-sizing: border-box; }
                    .explorer-window { width: min(960px, calc(100vw - 16px)); height: min(680px, calc(100vh - 48px)); margin: 0 auto; display: flex; flex-direction: column; }
                    .menu-bar { display: flex; gap: 18px; padding: 2px 6px 3px; border-bottom: 1px solid #808080; }
                    .toolbar { display: flex; align-items: end; gap: 6px; padding: 4px 6px; border-top: 1px solid #fff; border-bottom: 1px solid #808080; }
                    .toolbar button { min-width: 48px; height: 44px; padding: 2px 6px; display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 2px; }
                    .toolbar .separator { align-self: stretch; width: 1px; background: #808080; border-right: 1px solid #fff; margin: 0 4px; }
                    .address-row { display: flex; align-items: center; gap: 4px; padding: 3px 4px; }
                    .address-row label { white-space: nowrap; }
                    .address-box { flex: 1; display: flex; align-items: center; gap: 4px; padding: 2px 4px; background: white; min-height: 20px; }
                    .content { flex: 1; display: grid; grid-template-columns: 235px 1fr; min-height: 0; gap: 4px; padding: 0 4px 4px; }
                    .left-pane, .right-pane { background: white; overflow: auto; }
                    .left-title { display: flex; justify-content: space-between; align-items: center; padding: 2px 4px; background: #c0c0c0; border-bottom: 1px solid #808080; }
                    .folder-tree { margin: 0; min-height: calc(100% - 22px); }
                    .folder-tree a { color: #000; text-decoration: none; }
                    .folder-tree a:hover .folder-name { text-decoration: underline; }
                    .folder-tree a.selected { background: #000080; color: #fff; }
                    .file-area { min-height: 100%; padding: 4px; box-sizing: border-box; display: flex; align-content: flex-start; align-items: flex-start; flex-wrap: wrap; gap: 2px 8px; }
                    .explorer-item { width: 86px; min-height: 74px; padding: 3px; border: 1px solid transparent; color: #000; text-align: center; cursor: default; user-select: none; box-sizing: border-box; }
                    .explorer-item:focus { outline: 1px dotted #000; outline-offset: -2px; }
                    .explorer-item.selected { background: #000080; color: #fff; border-color: #000080; }
                    .explorer-icon { display: block; font-size: 31px; line-height: 34px; height: 36px; }
                    .explorer-name { display: block; word-break: break-word; font-size: 14px; line-height: 16px; }
                    .status-bar { padding: 0 4px 4px; }
                </style>
            </head>
            <body>
                <div class="desktop">
                    <div class="window explorer-window">
                        <div class="title-bar">
                            <div class="title-bar-text">Exploring - {{WebUtility.HtmlEncode(currentFolderName)}}</div>
                            <div class="title-bar-controls">
                                <button aria-label="Minimize"></button>
                                <button aria-label="Maximize"></button>
                                <button aria-label="Close"></button>
                            </div>
                        </div>
                        <div class="window-body" style="display: flex; flex: 1; flex-direction: column; margin: 0; min-height: 0;">
                            <div class="menu-bar"><span>File</span><span>Edit</span><span>View</span><span>Go</span><span>Favorites</span><span>Tools</span><span>Help</span></div>
                            <div class="toolbar">
                                <button onclick="history.back()"><span>◀</span><span>Back</span></button>
                                <button onclick="history.forward()"><span>▶</span><span>Forward</span></button>
                                <button onclick="location.href='../'"><span>⬆</span><span>Up</span></button>
                            </div>
                            <div class="address-row">
                                <label>Address</label>
                                <div class="sunken-panel address-box"><span>🖥️</span><span>{{WebUtility.HtmlEncode(currentFolderName)}}</span></div>
                            </div>
                            <div class="content">
                                <div class="sunken-panel left-pane">
                                    <div class="left-title"><span>All Folders</span><span>×</span></div>
                                    <ul class="tree-view folder-tree">
                                        <li><strong><a href="/" class="{{(string.IsNullOrWhiteSpace(currentRelativePath) ? "selected" : string.Empty)}}"><span>🖥️</span> <span class="folder-name">My Computer</span></a></strong></li>
            """);

        AppendDirectoryTree(html, rootDirectory, string.Empty, currentRelativePath);

        html.Append("""
                                    </ul>
                                </div>
                                <div class="sunken-panel right-pane">
                                    <div class="file-area" id="fileArea">
            """);

        foreach (var item in items)
        {
            var encodedUrl = Uri.EscapeDataString(item.Name);
            var href = item.IsDirectory ? $"./{encodedUrl}/" : $"./{encodedUrl}";

            AppendExplorerItem(html, item.Name, href, GetEmoji(item));
        }

        html.Append($$"""
                                    </div>
                                </div>
                            </div>
                            <div class="status-bar">
                                <p class="status-bar-field">{{items.Length}} object(s)</p>
                                <p class="status-bar-field" id="selectionStatus">Ready</p>
                                <p class="status-bar-field">{{WebUtility.HtmlEncode(currentFolderName)}}</p>
                            </div>
                        </div>
                    </div>
                </div>
                <script>
                    const fileArea = document.getElementById('fileArea');
                    const selectionStatus = document.getElementById('selectionStatus');

                    fileArea.addEventListener('click', event => {
                        const item = event.target.closest('.explorer-item');
                        if (!item) {
                            return;
                        }

                        fileArea.querySelectorAll('.explorer-item.selected').forEach(selectedItem => selectedItem.classList.remove('selected'));
                        item.classList.add('selected');
                        item.focus();
                        selectionStatus.textContent = item.dataset.name;
                    });

                    fileArea.addEventListener('dblclick', event => {
                        const item = event.target.closest('.explorer-item');
                        if (item) {
                            location.href = item.dataset.href;
                        }
                    });

                    fileArea.addEventListener('keydown', event => {
                        if (event.key !== 'Enter') {
                            return;
                        }

                        const item = event.target.closest('.explorer-item');
                        if (item) {
                            location.href = item.dataset.href;
                        }
                    });
                </script>
            </body>
            </html>
            """);

        var response = context.Response;
        response.ContentType = "text/html; charset=utf-8";

        await response.WriteAsync(html.ToString(), context.RequestAborted);
    }

    private static void AppendExplorerItem(StringBuilder html, string name, string href, string emoji)
    {
        html.Append($"""
                                            <div class="explorer-item" role="link" tabindex="0" data-href="{WebUtility.HtmlEncode(href)}" data-name="{WebUtility.HtmlEncode(name)}">
                                                <span class="explorer-icon">{emoji}</span>
                                                <span class="explorer-name">{WebUtility.HtmlEncode(name)}</span>
                                            </div>
            """);
    }

    private static void AppendDirectoryTree(StringBuilder html, DirectoryInfo directory, string relativePath, string currentRelativePath)
    {
        var selectedClass = string.Equals(relativePath, currentRelativePath, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(relativePath)
            ? "selected"
            : string.Empty;
        var href = string.IsNullOrWhiteSpace(relativePath)
            ? "/"
            : $"/{string.Join('/', relativePath.Split(Path.DirectorySeparatorChar).Select(Uri.EscapeDataString))}/";

        html.Append($"""
                                            <li><a href="{WebUtility.HtmlEncode(href)}" class="{selectedClass}"><span>📁</span> <span class="folder-name">{WebUtility.HtmlEncode(directory.Name)}</span></a>
                """);

        var childDirectories = directory.EnumerateDirectories()
            .OrderBy(childDirectory => childDirectory.Name, fileNameComparer)
            .ToArray();

        if (childDirectories.Length > 0)
        {
            html.AppendLine("<ul>");
            foreach (var childDirectory in childDirectories)
            {
                var childRelativePath = string.IsNullOrWhiteSpace(relativePath)
                    ? childDirectory.Name
                    : Path.Combine(relativePath, childDirectory.Name);

                AppendDirectoryTree(html, childDirectory, childRelativePath, currentRelativePath);
            }

            html.AppendLine("                                            </ul>");
        }

        html.AppendLine("                                            </li>");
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