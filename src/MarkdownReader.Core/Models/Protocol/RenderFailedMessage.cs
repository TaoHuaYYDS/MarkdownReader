namespace MarkdownReader.Core.Models.Protocol;

public sealed record RenderFailedMessage(string DocId, long RequestId, string Message) : ReaderProtocolMessage;
