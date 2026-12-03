using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;

namespace LakaKwietna.Server.Hosting;

public static class WebGlFiles
{
    public static bool Use(WebApplication app, string directory)
    {
        if (!Directory.Exists(directory))
        {
            return false;
        }

        var files = new PhysicalFileProvider(Path.GetFullPath(directory));
        app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = files });
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = files,
            ContentTypeProvider = new WebGlContentTypes(),
            OnPrepareResponse = context =>
            {
                var encoding = EncodingOf(context.File.Name);
                if (encoding is not null)
                {
                    context.Context.Response.Headers.ContentEncoding = encoding;
                }
            },
        });
        return true;
    }

    public static string? EncodingOf(string fileName) =>
        fileName.EndsWith(".br", StringComparison.OrdinalIgnoreCase) ? "br"
        : fileName.EndsWith(".gz", StringComparison.OrdinalIgnoreCase) ? "gzip"
        : null;

    private sealed class WebGlContentTypes : IContentTypeProvider
    {
        private readonly FileExtensionContentTypeProvider _types = new()
        {
            Mappings =
            {
                [".data"] = "application/octet-stream",
                [".unityweb"] = "application/octet-stream",
            },
        };

        public bool TryGetContentType(string subpath, out string contentType)
        {
            var path = EncodingOf(subpath) is null ? subpath : Path.ChangeExtension(subpath, null);
            return _types.TryGetContentType(path, out contentType!);
        }
    }
}
