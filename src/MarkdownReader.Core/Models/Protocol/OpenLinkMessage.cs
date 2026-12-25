namespace MarkdownReader.Core.Models.Protocol;

public sealed record OpenLinkMessage(string Href) : ReaderProtocolMessage;
