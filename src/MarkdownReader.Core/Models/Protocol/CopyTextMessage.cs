namespace MarkdownReader.Core.Models.Protocol;

public sealed record CopyTextMessage(long RequestId, string Text) : ReaderProtocolMessage;
