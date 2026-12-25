using Avalonia.Input.Platform;
using MarkdownReader.App.Common;
using MarkdownReader.App.Models;
using MarkdownReader.Core.Models;
using MarkdownReader.Core.Models.Protocol;

namespace MarkdownReader.App.ViewModels;

public sealed partial class MainWindowViewModel
{
    private bool IsCurrentMessage(string docId, long requestId)
    {
        return requestId == _requestId && string.Equals(docId, _readerServer.CurrentDocumentId, StringComparison.Ordinal);
    }

    private void OnBridgeMessage(object? sender, ReaderProtocolMessage message)
    {
        switch (message)
        {
            case ReadyMessage:
                if (ReaderHostState == ReaderHostState.Starting)
                {
                    AppLog.Info("Reader page ready; host state -> Active");
                    StopReadyTimeout();
                    _startingRequestId = 0;
                    ReaderHostState = ReaderHostState.Active;
                    _ = ResyncEditAfterBridgeReadyAsync();
                    IsWebViewVisible = true;
                    IsStateViewVisible = false;
                    IsStateSecondaryVisible = false;
                }

                break;
            case OutlineChangedMessage outline:
                if (IsCurrentMessage(outline.DocId, outline.RequestId))
                {
                    Outline.SetItems(outline.Items);
                }

                break;
            case ActiveHeadingChangedMessage active:
                if (string.Equals(active.DocId, _readerServer.CurrentDocumentId, StringComparison.Ordinal))
                {
                    Outline.SetActive(active.Id);
                }

                break;
            case RenderCompletedMessage completed:
                if (IsCurrentMessage(completed.DocId, completed.RequestId) && ReaderHostState == ReaderHostState.Active)
                {
                    AppLog.Info($"Document rendered: docId={completed.DocId}, requestId={completed.RequestId}, durationMs={completed.DurationMs}");
                    IsStateViewVisible = false;
                    IsWebViewVisible = true;
                }

                break;
            case RenderFailedMessage failed:
                AppLog.Error($"Document render failed: docId={failed.DocId}, requestId={failed.RequestId}, message={failed.Message}");
                if (IsCurrentMessage(failed.DocId, failed.RequestId))
                {
                    EnterDocumentError(UiText.StateDocumentErrorTitle, failed.Message);
                }

                break;
            case OpenLinkMessage link:
                _ = HandleOpenLinkAsync(link.Href);
                break;
            case CopyTextMessage copy:
                _ = HandleCopyTextAsync(copy);
                break;
            case EditorScrollSyncMessage scrollSync:
HandlePreviewScrollSync(scrollSync.Ratio, scrollSync.Line);
                break;
            case SaveRequestedMessage:
                if (IsEditMode)
                {
                    _ = SaveCurrentDocumentAsync();
                }

                break;
            case ClientErrorMessage error:
                _clientErrorCount++;
                AddDiagnostic($"client error: {error.Message}");
                AppLog.Error($"Web reader client error (docId={_readerServer.CurrentDocumentId}): {error.Message}");
                break;
        }
    }

    private void OnBridgePageLoadFailed(object? sender, EventArgs e)
    {
        AppLog.Error($"WebView page load failed (hostState={ReaderHostState})");
        if (ReaderHostState == ReaderHostState.Starting)
        {
            EnterReaderFault(UiText.StateReaderFaultTitle, UiText.WebViewUnavailable);
        }
        else if (ReaderHostState == ReaderHostState.Active)
        {
            EnterReaderFault(UiText.DocumentRenderFailed, UiText.WebViewUnavailable);
        }
    }

    private async Task HandleOpenLinkAsync(string href)
    {
        if (string.IsNullOrWhiteSpace(_rootPath) || string.IsNullOrWhiteSpace(_currentDocumentPath))
        {
            AppLog.Info($"Blocked link because no document context is available: href={href}");
            ShowNotice(UiText.LinkBlocked);
            return;
        }

        var resolved = _pathResolver.ResolveLink(_rootPath, _currentDocumentPath, href);
        switch (resolved.Kind)
        {
            case LinkKind.Anchor:
                break;
            case LinkKind.External:
                if (!Uri.TryCreate(resolved.Target, UriKind.Absolute, out var uri) || !await _platformLauncher.OpenUriAsync(uri))
                {
                    AppLog.Error($"Failed to open external link: {href}");
                    ShowNotice(UiText.LinkOpenFailed);
                }

                break;
            case LinkKind.Markdown:
                AppLog.Info($"Following internal document link: href={href}");
                await OpenDocumentAsync(resolved.Target, resolved.Fragment);
                break;
            case LinkKind.LocalFile:
                if (!await _platformLauncher.OpenFileAsync(resolved.Target))
                {
                    AppLog.Error($"Failed to open local link target: {resolved.Target}");
                    ShowNotice(UiText.LinkOpenFailed);
                }

                break;
            default:
                AppLog.Info($"Blocked link: href={href}");
                ShowNotice(UiText.LinkBlocked);
                break;
        }
    }

    private async Task HandleCopyTextAsync(CopyTextMessage message)
    {
        var success = false;
        try
        {
            if (_ownerWindow?.Clipboard is { } clipboard)
            {
                await clipboard.SetTextAsync(message.Text);
                success = true;
            }
        }
        catch (Exception ex)
        {
            AddDiagnostic($"clipboard write failed: {ex.Message}");
            AppLog.Error("Clipboard write failed", ex);
        }

        try
        {
            await _bridge.SendClipboardResultAsync(message.RequestId, success);
        }
        catch (Exception ex)
        {
            AddDiagnostic($"clipboard result delivery failed: {ex.Message}");
            AppLog.Error("Clipboard result delivery failed", ex);
        }
    }
}
