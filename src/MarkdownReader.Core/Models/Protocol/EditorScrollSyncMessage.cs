namespace MarkdownReader.Core.Models.Protocol;

public sealed record EditorScrollSyncMessage(double? Ratio = null, double? Line = null) : ReaderProtocolMessage;
