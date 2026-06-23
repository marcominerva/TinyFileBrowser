# TinyFileBrowser

TinyFileBrowser is a small ASP.NET Core application that exposes a local folder through a web-based file browser.

The application is intended as a simple demo of ASP.NET Core static file serving, directory browsing, Basic authentication, and custom directory listing UI rendering.

## Features

- Serves files from a configured physical folder.
- Enables directory browsing through ASP.NET Core `UseFileServer`.
- Protects access with Basic authentication.
- Supports custom directory formatters.
- Includes a Bootstrap-based directory formatter.
- Includes a Windows 98-inspired directory formatter powered by [98.css](https://jdan.github.io/98.css/).
- Supports single-click selection and double-click opening in the Windows 98-style formatter.
- Supports browser history navigation through Back and Forward buttons in the custom UI.
- Supports an optional file provider that can expose only PDF files.

## How it works

The application configures an ASP.NET Core middleware pipeline that:

1. Redirects HTTP requests to HTTPS.
2. Requires Basic authentication before serving files.
3. Serves files and directory listings from a physical folder using `UseFileServer`.
4. Uses a custom `IDirectoryFormatter` to render directory contents as HTML.

## Project structure

The project keeps the application startup in `TinyFileBrowser/Program.cs` and organizes supporting components by responsibility:

- `TinyFileBrowser/Authentication/BasicAuthenticationMiddleware.cs`: Basic authentication middleware.
- `TinyFileBrowser/Formatters/ListDirectoryFormatter.cs`: Bootstrap-based directory formatter.
- `TinyFileBrowser/Formatters/Windows98DirectoryFormatter.cs`: Windows 98-style directory formatter.
- `TinyFileBrowser/FileProviders/PdfOnlyFileProvider.cs`: optional file provider that exposes only folders and PDF files.

The physical root folder is configured in `Program.cs`:

```csharp
var fileBrowserRootPath = @"D:\Archive";
```

Files are served through a `PhysicalFileProvider`:

```csharp
FileProvider = new PhysicalFileProvider(fileBrowserRootPath)
```

Directory browsing is enabled with:

```csharp
EnableDirectoryBrowsing = true
```

## Authentication

The demo uses Basic authentication implemented by `BasicAuthenticationMiddleware` in `TinyFileBrowser/Authentication/BasicAuthenticationMiddleware.cs`.

The current implementation accepts credentials only when the username and password are the same value.

For example, these credentials are valid:

```text
demo:demo
```

These credentials are rejected:

```text
demo:password
```

The authentication logic is intentionally simple because this project is used as a demo.

## Directory formatters

The project contains these directory formatter implementations under `TinyFileBrowser/Formatters`:

- `ListDirectoryFormatter`: a Bootstrap-based table formatter.
- `Windows98DirectoryFormatter`: a Windows 98-style file explorer formatter.

The active formatter is configured in `Program.cs`:

```csharp
DirectoryBrowserOptions =
{
    Formatter = new ListDirectoryFormatter()
}
```

To enable the Windows 98-style formatter, use:

```csharp
Formatter = new Windows98DirectoryFormatter(fileBrowserRootPath)
```

## Windows 98-style formatter

`Windows98DirectoryFormatter` renders a file browser that resembles the Windows 98 File Explorer UI.

It uses [98.css](https://jdan.github.io/98.css/) from a CDN:

```html
<link rel="stylesheet" href="https://unpkg.com/98.css">
```

The formatter provides:

- a title bar;
- a menu bar;
- Back, Forward, and Up toolbar buttons;
- an address bar;
- a left-side folder tree;
- a right-side file area;
- a status bar.

Files and folders in the right-side area behave similarly to classic desktop file managers:

- single click selects an item;
- double click opens a file or navigates into a folder;
- pressing Enter on a selected item opens it.

The Back and Forward buttons use the browser history API.

## Content types and downloads

Static file behavior depends on the response headers sent by ASP.NET Core and interpreted by the browser.

- `Content-Type` tells the browser what kind of file is being served.
- `Content-Disposition: attachment` forces a download.
- Without `Content-Disposition: attachment`, the browser may display supported file types inline.

The project includes commented examples for customizing content types with `FileExtensionContentTypeProvider` and response headers with `OnPrepareResponse`.

## PDF-only provider

The `PdfOnlyFileProvider` class in `TinyFileBrowser/FileProviders/PdfOnlyFileProvider.cs` demonstrates how to wrap another `IFileProvider` and expose only folders and PDF files.

This can be used to hide and block access to non-PDF files through the file provider layer.