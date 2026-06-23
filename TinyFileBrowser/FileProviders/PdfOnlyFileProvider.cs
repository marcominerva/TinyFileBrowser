using System.Collections;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;

namespace TinyFileBrowser.FileProviders;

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