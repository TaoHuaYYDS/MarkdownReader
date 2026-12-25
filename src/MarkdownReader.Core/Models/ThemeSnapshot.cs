namespace MarkdownReader.Core.Models;

public sealed record ThemeSnapshot(string Theme, bool IsDark, IReadOnlyDictionary<string, string> Tokens);
