using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using MarkdownReader.App.Common;
using MarkdownReader.Core.Models;

namespace MarkdownReader.App.Services;

public sealed partial class LoopbackReaderServer
{
    private static readonly StringComparison PathComparison =
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    private static readonly JsonSerializerOptions DocumentJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static readonly Dictionary<string, string> StaticContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".html"] = "text/html; charset=utf-8",
        [".js"] = "text/javascript; charset=utf-8",
        [".css"] = "text/css; charset=utf-8",
        [".woff2"] = "font/woff2",
        [".woff"] = "font/woff",
        [".ttf"] = "font/ttf",
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".gif"] = "image/gif",
        [".webp"] = "image/webp",
        [".svg"] = "image/svg+xml",
        [".ico"] = "image/x-icon",
    };

    private static readonly Dictionary<string, string> ImageContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".gif"] = "image/gif",
        [".webp"] = "image/webp",
        [".svg"] = "image/svg+xml",
        [".bmp"] = "image/bmp",
        [".avif"] = "image/avif",
        [".ico"] = "image/x-icon",
    };

    private RouteResult Route(string path, string query)
    {
        var token = _token;
        if (string.IsNullOrEmpty(token))
        {
            return NotFound();
        }

        if (path.StartsWith("/reader/", StringComparison.Ordinal))
        {
            return ServeStatic(path["/reader/".Length..]);
        }

        var prefix = "/" + token + "/";
        if (!path.StartsWith(prefix, StringComparison.Ordinal))
        {
            return NotFound();
        }

        var relative = path[prefix.Length..];
        if (relative.StartsWith("reader/", StringComparison.Ordinal))
        {
            return ServeStatic(relative["reader/".Length..]);
        }

        if (relative.StartsWith("api/document/", StringComparison.Ordinal))
        {
            return ServeDocument(relative["api/document/".Length..]);
        }

        if (relative.StartsWith("api/asset/", StringComparison.Ordinal))
        {
            return ServeAsset(relative["api/asset/".Length..], query);
        }

        return NotFound();
    }

    private RouteResult ServeStatic(string relativePath)
    {
        if (string.IsNullOrEmpty(relativePath))
        {
            relativePath = BaseData.ReaderIndexFileName;
        }

        if (!TryDecode(relativePath, out var decoded) || decoded.Length == 0 || decoded.Contains('\0') || decoded.Contains('\\') || decoded.StartsWith('/'))
        {
            return NotFound();
        }

        var segments = decoded.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0 || segments.Any(segment => segment is "." or ".."))
        {
            return NotFound();
        }

        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(Path.Combine(_assetsRoot, Path.Combine(segments)));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return NotFound();
        }

        if (!IsUnderDirectory(fullPath, _assetsRoot) || !File.Exists(fullPath))
        {
            return NotFound();
        }

        var extension = Path.GetExtension(fullPath);
        if (!StaticContentTypes.TryGetValue(extension, out var contentType))
        {
            return NotFound();
        }

        if (segments.Length == 1 && segments[0].Equals(BaseData.ReaderIndexFileName, StringComparison.OrdinalIgnoreCase))
        {
            string html;
            try
            {
                html = File.ReadAllText(fullPath, Encoding.UTF8);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return NotFound();
            }

            html = html.Replace(BaseData.BootStylePlaceholder, BuildBootStyle(), StringComparison.Ordinal);
            return RouteResult.Bytes(Encoding.UTF8.GetBytes(html), contentType, "no-store", isHtml: true);
        }

        return RouteResult.File(fullPath, contentType, "public, max-age=31536000, immutable");
    }

    private RouteResult ServeDocument(string rawDocId)
    {
        DocumentContent? document;
        string currentId;
        lock (_sync)
        {
            document = _document;
            currentId = _docId;
        }

        if (document is null || !TryDecode(rawDocId, out var docId) || !string.Equals(docId, currentId, StringComparison.Ordinal))
        {
            return NotFound();
        }

        var payload = JsonSerializer.Serialize(
            new { docId = currentId, fileName = document.FileName, markdown = document.Text },
            DocumentJsonOptions);
        return RouteResult.Bytes(Encoding.UTF8.GetBytes(payload), "application/json; charset=utf-8", "no-store");
    }

    private RouteResult ServeAsset(string rawDocId, string query)
    {
        string? rootPath;
        DocumentContent? document;
        string currentId;
        lock (_sync)
        {
            rootPath = _rootPath;
            document = _document;
            currentId = _docId;
        }

        if (rootPath is null || document is null)
        {
            return NotFound();
        }

        if (!TryDecode(rawDocId, out var docId) || !string.Equals(docId, currentId, StringComparison.Ordinal))
        {
            return NotFound();
        }

        if (!TryGetQueryValue(query, "href", out var encodedHref) || !TryDecode(encodedHref, out var href) || href.Length == 0)
        {
            return NotFound();
        }

        var resolution = _pathResolver.ResolveAsset(rootPath, document.FullPath, href);
        if (!resolution.IsAllowed || string.IsNullOrEmpty(resolution.FullPath) || !File.Exists(resolution.FullPath))
        {
            return NotFound();
        }

        var extension = Path.GetExtension(resolution.FullPath);
        if (!ImageContentTypes.TryGetValue(extension, out var contentType))
        {
            return NotFound();
        }

        return RouteResult.File(resolution.FullPath, contentType, "no-store");
    }

    private string BuildBootStyle()
    {
        ThemeSnapshot? snapshot;
        lock (_sync)
        {
            snapshot = _themeSnapshot;
        }

        var builder = new StringBuilder("<style>:root{");
        if (snapshot is not null)
        {
            foreach (var (key, value) in snapshot.Tokens)
            {
                if (key.StartsWith("--mr-", StringComparison.Ordinal) && IsValidHexColor(value))
                {
                    builder.Append(key).Append(':').Append(value).Append(';');
                }
            }
        }

        builder.Append("}html,body{background:var(--mr-bg-reader);color:var(--mr-text)}</style>");
        return builder.ToString();
    }

    private static bool IsValidHexColor(string value)
    {
        if (value.Length != 7 || value[0] != '#')
        {
            return false;
        }

        for (var i = 1; i < value.Length; i++)
        {
            if (!Uri.IsHexDigit(value[i]))
            {
                return false;
            }
        }

        return true;
    }

    private static bool TryGetQueryValue(string query, string key, out string rawValue)
    {
        rawValue = string.Empty;
        foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var equalsIndex = pair.IndexOf('=');
            var name = equalsIndex >= 0 ? pair[..equalsIndex] : pair;
            if (!name.Equals(key, StringComparison.Ordinal))
            {
                continue;
            }

            rawValue = equalsIndex >= 0 ? pair[(equalsIndex + 1)..] : string.Empty;
            return true;
        }

        return false;
    }

    private static bool TryDecode(string value, out string decoded)
    {
        try
        {
            decoded = Uri.UnescapeDataString(value);
            return true;
        }
        catch (UriFormatException)
        {
            decoded = string.Empty;
            return false;
        }
    }

    private static bool IsUnderDirectory(string fullPath, string directory)
    {
        var normalizedDirectory = Path.TrimEndingDirectorySeparator(directory);
        var prefix = normalizedDirectory.EndsWith(Path.DirectorySeparatorChar)
            ? normalizedDirectory
            : normalizedDirectory + Path.DirectorySeparatorChar;
        return fullPath.StartsWith(prefix, PathComparison);
    }

    private static RouteResult NotFound() => RouteResult.Error(404, "Not Found");
}
