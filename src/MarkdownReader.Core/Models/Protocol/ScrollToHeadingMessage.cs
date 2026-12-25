namespace MarkdownReader.Core.Models.Protocol;

public sealed record ScrollToHeadingMessage(string Id) : ReaderProtocolMessage;
