namespace MarkdownReader.Core.Models;

public sealed record AssetResolution(bool IsAllowed, string? FullPath, string? Error);
