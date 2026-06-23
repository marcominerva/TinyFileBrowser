using System.Globalization;
using System.Net;
using System.Text;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;

namespace TinyFileBrowser.Formatters;

public class Windows98DirectoryFormatter(string rootPath) : IDirectoryFormatter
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
