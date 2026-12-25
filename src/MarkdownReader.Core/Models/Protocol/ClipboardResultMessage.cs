namespace MarkdownReader.Core.Models.Protocol;

public sealed record ClipboardResultMessage(long RequestId, bool Success) : ReaderProtocolMessage;
