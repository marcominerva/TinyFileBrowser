using System.Globalization;
using System.Net;
using System.Text;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;

namespace TinyFileBrowser.Formatters;

public class ListDirectoryFormatter : IDirectoryFormatter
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
