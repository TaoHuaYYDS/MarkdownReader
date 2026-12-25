namespace MarkdownReader.Core.Models.Protocol;

public sealed record ActiveHeadingChangedMessage(string DocId, string? Id) : ReaderProtocolMessage;
