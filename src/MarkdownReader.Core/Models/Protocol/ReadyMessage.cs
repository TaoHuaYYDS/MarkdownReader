namespace MarkdownReader.Core.Models.Protocol;

public sealed record ReadyMessage(int ProtocolVersion) : ReaderProtocolMessage;
