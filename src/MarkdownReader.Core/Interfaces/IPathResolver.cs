using MarkdownReader.Core.Models;

namespace MarkdownReader.Core.Interfaces;

public interface IPathResolver
{
    ResolvedLink ResolveLink(string rootPath, string documentPath, string rawHref);
    AssetResolution ResolveAsset(string rootPath, string documentPath, string rawHref);
}
