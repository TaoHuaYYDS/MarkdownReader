using System.Security;
using MarkdownReader.Core.Common;
using MarkdownReader.Core.Interfaces;
using MarkdownReader.Core.Models;

namespace MarkdownReader.Core.Services;

public sealed class PathResolver : IPathResolver
{
    private static readonly StringComparison PathComparison =
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    public ResolvedLink ResolveLink(string rootPath, string documentPath, string rawHref)
    {
        if (!TryCreateContext(rootPath, documentPath, out var root, out var document))
        {
            return Blocked();
        }

        if (string.IsNullOrWhiteSpace(rawHref) || rawHref.Length > BaseData.MaxHrefLength)
        {
            return Blocked();
        }

        var raw = rawHref.Trim();
        if (raw.Length == 0)
        {
            return Blocked();
        }

        if (raw[0] == '#')
        {
            return TryUnescape(raw[1..], out var anchor) && !anchor.Contains('\0')
                ? new ResolvedLink(LinkKind.Anchor, string.Empty, anchor)
                : Blocked();
        }

        if (raw.StartsWith("//", StringComparison.Ordinal))
        {
            return Blocked();
        }

        if (Uri.TryCreate(raw, UriKind.Absolute, out var absolute))
        {
            return IsExternalScheme(absolute.Scheme)
                ? new ResolvedLink(LinkKind.External, absolute.AbsoluteUri, null)
                : Blocked();
        }

        if (!TryResolveLocalTarget(root, document, raw, out var target, out var fragment, out _) || !File.Exists(target))
        {
            return Blocked();
        }

        var extension = Path.GetExtension(target);
        if (BaseData.SupportedDocumentExtensions.Contains(extension))
        {
            return new ResolvedLink(LinkKind.Markdown, target, fragment);
        }

        if (BaseData.ImageAssetExtensions.Contains(extension) || BaseData.LinkLocalFileExtraExtensions.Contains(extension))
        {
            return new ResolvedLink(LinkKind.LocalFile, target, fragment);
        }

        return Blocked();
    }

    public AssetResolution ResolveAsset(string rootPath, string documentPath, string rawHref)
    {
        if (!TryCreateContext(rootPath, documentPath, out var root, out var document))
        {
            return Deny("invalid root or document path");
        }

        if (string.IsNullOrWhiteSpace(rawHref) || rawHref.Length > BaseData.MaxHrefLength)
        {
            return Deny("invalid href");
        }

        var raw = rawHref.Trim();
        if (raw.Length == 0 || raw[0] == '#' || raw.StartsWith("//", StringComparison.Ordinal))
        {
            return Deny("invalid asset href");
        }

        if (Uri.TryCreate(raw, UriKind.Absolute, out _))
        {
            return Deny("absolute uris are not local assets");
        }

        if (!TryResolveLocalTarget(root, document, raw, out var target, out _, out var error))
        {
            return Deny(error);
        }

        if (!File.Exists(target))
        {
            return Deny("asset does not exist");
        }

        if (!BaseData.ImageAssetExtensions.Contains(Path.GetExtension(target)))
        {
            return Deny("not an allowed image asset");
        }

        return new AssetResolution(true, target, null);
    }

    private static bool TryCreateContext(string rootPath, string documentPath, out string root, out string document)
    {
        root = string.Empty;
        document = string.Empty;

        if (string.IsNullOrWhiteSpace(rootPath) || string.IsNullOrWhiteSpace(documentPath))
        {
            return false;
        }

        try
        {
            root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(rootPath));
            document = Path.GetFullPath(documentPath);
            return Directory.Exists(root) && !string.IsNullOrEmpty(Path.GetDirectoryName(document));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException or SecurityException)
        {
            return false;
        }
    }

    private static bool TryResolveLocalTarget(
        string root,
        string document,
        string raw,
        out string targetFullPath,
        out string? fragment,
        out string error)
    {
        targetFullPath = string.Empty;
        fragment = null;
        error = string.Empty;

        var hashIndex = raw.IndexOf('#');
        var beforeHash = hashIndex >= 0 ? raw[..hashIndex] : raw;
        if (hashIndex >= 0)
        {
            if (!TryUnescape(raw[(hashIndex + 1)..], out var decodedFragment) || decodedFragment.Contains('\0'))
            {
                error = "invalid fragment";
                return false;
            }

            fragment = decodedFragment;
        }

        var queryIndex = beforeHash.IndexOf('?');
        var pathPart = queryIndex >= 0 ? beforeHash[..queryIndex] : beforeHash;
        if (pathPart.Length == 0)
        {
            error = "empty path";
            return false;
        }

        if (!TryUnescape(pathPart, out var decoded))
        {
            error = "invalid path encoding";
            return false;
        }

        if (decoded.Length == 0 || decoded.Contains('\0') || decoded.Contains(':'))
        {
            error = "invalid path";
            return false;
        }

        var normalized = decoded
            .Replace('/', Path.DirectorySeparatorChar)
            .Replace('\\', Path.DirectorySeparatorChar);
        if (Path.IsPathRooted(normalized))
        {
            error = "rooted path";
            return false;
        }

        string combined;
        try
        {
            var documentDirectory = Path.GetDirectoryName(document)!;
            combined = Path.GetFullPath(Path.Combine(documentDirectory, normalized));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException or SecurityException)
        {
            error = "invalid path";
            return false;
        }

        if (!IsUnderRoot(combined, root))
        {
            error = "outside root";
            return false;
        }

        if (!HasNoHiddenOrIgnoredSegments(root, combined))
        {
            error = "hidden or ignored target";
            return false;
        }

        if (!File.Exists(combined) && !Directory.Exists(combined))
        {
            error = "target does not exist";
            return false;
        }

        if (HasReparsePointInDirectoryChain(root, combined))
        {
            error = "symlinked directories are not allowed";
            return false;
        }

        var effective = combined;
        if (File.Exists(combined))
        {
            FileAttributes attributes;
            try
            {
                attributes = File.GetAttributes(combined);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                error = "target is inaccessible";
                return false;
            }

            if (attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                FileSystemInfo? resolved;
                try
                {
                    resolved = new FileInfo(combined).ResolveLinkTarget(returnFinalTarget: true);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    resolved = null;
                }

                if (resolved is null || !TryGetRealRoot(root, out var realRoot))
                {
                    error = "unresolvable symlink";
                    return false;
                }

                effective = Path.GetFullPath(resolved.FullName);
                if (!IsUnderRoot(effective, realRoot) || !HasNoHiddenOrIgnoredSegments(realRoot, effective))
                {
                    error = "symlink escapes root";
                    return false;
                }
            }
        }

        targetFullPath = effective;
        return true;
    }

    private static bool HasReparsePointInDirectoryChain(string root, string target)
    {
        var current = Path.GetDirectoryName(target);
        while (!string.IsNullOrEmpty(current) && !string.Equals(current, root, PathComparison))
        {
            if (!IsUnderRoot(current, root) || string.Equals(current, root, PathComparison))
            {
                return true;
            }

            try
            {
                if (File.GetAttributes(current).HasFlag(FileAttributes.ReparsePoint))
                {
                    return true;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return true;
            }

            var parent = Path.GetDirectoryName(current);
            if (string.IsNullOrEmpty(parent) || string.Equals(parent, current, PathComparison))
            {
                break;
            }

            current = parent;
        }

        return false;
    }

    private static bool TryGetRealRoot(string root, out string realRoot)
    {
        realRoot = root;
        try
        {
            if (!Directory.Exists(root) || !File.GetAttributes(root).HasFlag(FileAttributes.ReparsePoint))
            {
                return true;
            }

            var resolved = new DirectoryInfo(root).ResolveLinkTarget(returnFinalTarget: true);
            if (resolved is null || !Directory.Exists(resolved.FullName))
            {
                return false;
            }

            realRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(resolved.FullName));
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static bool HasNoHiddenOrIgnoredSegments(string basePath, string target)
    {
        var relative = Path.GetRelativePath(basePath, target);
        var segments = relative.Split(
            new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
            StringSplitOptions.RemoveEmptyEntries);

        foreach (var segment in segments)
        {
            if (segment is "." or ".." || segment.StartsWith('.'))
            {
                return false;
            }

            if (BaseData.IgnoredDirectoryNames.Contains(segment))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsUnderRoot(string target, string root)
    {
        var normalizedRoot = Path.TrimEndingDirectorySeparator(root);
        var prefix = normalizedRoot.EndsWith(Path.DirectorySeparatorChar)
            ? normalizedRoot
            : normalizedRoot + Path.DirectorySeparatorChar;
        return target.StartsWith(prefix, PathComparison);
    }

    private static bool IsExternalScheme(string scheme)
    {
        return scheme.Equals("http", StringComparison.OrdinalIgnoreCase)
            || scheme.Equals("https", StringComparison.OrdinalIgnoreCase)
            || scheme.Equals("mailto", StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryUnescape(string value, out string decoded)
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

    private static ResolvedLink Blocked() => new(LinkKind.Blocked, string.Empty, null);

    private static AssetResolution Deny(string error) => new(false, null, error);
}
