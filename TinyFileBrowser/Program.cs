using System.Net.Mime;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;
using TinyFileBrowser.Authentication;
using TinyFileBrowser.Formatters;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseHttpsRedirection();

app.UseMiddleware<BasicAuthenticationMiddleware>();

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
        Formatter = new ListDirectoryFormatter()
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

app.MapGet("/file", () =>
{
    var bytes = "hello"u8.ToArray();
    var lastModified = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);
    return TypedResults.File(bytes, "text/plain", lastModified: lastModified, entityTag: null);
});

app.Run();
