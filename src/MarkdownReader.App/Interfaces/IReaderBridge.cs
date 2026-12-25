using MarkdownReader.App.Models;
using MarkdownReader.Core.Models;
using MarkdownReader.Core.Models.Protocol;

namespace MarkdownReader.App.Interfaces;

public interface IReaderBridge
{
    event EventHandler<ReaderProtocolMessage>? MessageReceived;
    event EventHandler? PageLoadFailed;
    bool IsReady { get; }
    void Attach(IReaderHost host);
    void Detach();
    void ResetForNewPage();
    Task SendThemeAsync(ThemeSnapshot theme, CancellationToken cancellationToken = default);
    Task SendTypographyAsync(ReaderTypography typography, CancellationToken cancellationToken = default);
    Task LoadDocumentAsync(string docId, long requestId, string? fragment, CancellationToken cancellationToken = default, bool preserveScroll = false);
    Task ScrollToHeadingAsync(string headingId, CancellationToken cancellationToken = default);
    Task SendClipboardResultAsync(long requestId, bool success, CancellationToken cancellationToken = default);
    Task SendPreviewUpdateAsync(string markdown, CancellationToken cancellationToken = default);
    Task SendEditModeAsync(bool enabled, CancellationToken cancellationToken = default);
    Task SendPreviewScrollRatioAsync(double ratio, CancellationToken cancellationToken = default);
}
