namespace MarkdownReader.Core.Models;

public sealed record ResolvedLink(LinkKind Kind, string Target, string? Fragment);
