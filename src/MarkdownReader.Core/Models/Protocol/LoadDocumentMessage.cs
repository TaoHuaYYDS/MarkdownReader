namespace MarkdownReader.Core.Models.Protocol;

public sealed record LoadDocumentMessage(
    string DocId,
    long RequestId,
    string? Fragment,
    bool PreserveScroll = false) : ReaderProtocolMessage;
