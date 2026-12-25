namespace MarkdownReader.Core.Models.Protocol;

public sealed record ThemeChangedMessage(
    string Theme,
    bool IsDark,
    IReadOnlyDictionary<string, string> Tokens) : ReaderProtocolMessage;
