namespace MarkdownReader.Core.Models.Protocol;

public sealed record RenderCompletedMessage(string DocId, long RequestId, long DurationMs) : ReaderProtocolMessage;
