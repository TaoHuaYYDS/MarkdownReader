using MarkdownReader.Core.Models;

namespace MarkdownReader.App.Models;

public sealed record ReaderTypography(
    double FontSize,
    string? FontFamily,
    double LineHeight,
    ReadingWidthMode ReadingWidth);
