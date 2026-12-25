namespace MarkdownReader.Core.Models;

public sealed record FileTreeLoadResult(IReadOnlyList<FileNode> Items, string? ErrorMessage);
