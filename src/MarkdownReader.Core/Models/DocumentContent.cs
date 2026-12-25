namespace MarkdownReader.Core.Models;

public sealed record DocumentContent(
    string FullPath,
    string FileName,
    string Text,
    string EncodingName,
    long ByteLength,
    DateTime LastWriteTimeUtc);
