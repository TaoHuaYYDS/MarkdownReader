namespace MarkdownReader.Core.Models.Protocol;

public sealed record ClientErrorMessage(string Message) : ReaderProtocolMessage;
