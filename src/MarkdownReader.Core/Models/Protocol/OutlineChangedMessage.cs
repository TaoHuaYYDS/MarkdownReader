namespace MarkdownReader.Core.Models.Protocol;

public sealed record OutlineChangedMessage(
    string DocId,
    long RequestId,
    IReadOnlyList<OutlineItem> Items) : ReaderProtocolMessage;
