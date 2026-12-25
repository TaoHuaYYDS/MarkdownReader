namespace MarkdownReader.Core.Models.Protocol;

public sealed record TypographyChangedMessage(
    double FontSize,
    string? FontFamily,
    double LineHeight,
    string ReadingWidth) : ReaderProtocolMessage;
