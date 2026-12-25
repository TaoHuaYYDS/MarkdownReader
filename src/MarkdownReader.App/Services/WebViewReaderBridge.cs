using System.Text.Json;
using System.Text.Json.Serialization;
using MarkdownReader.App.Common;
using MarkdownReader.App.Interfaces;
using MarkdownReader.App.Models;
using MarkdownReader.Core.Models;
using MarkdownReader.Core.Models.Protocol;

namespace MarkdownReader.App.Services;

public sealed class WebViewReaderBridge : IReaderBridge
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private IReaderHost? _host;
    private bool _isReady;
    private ThemeSnapshot? _theme;
    private ReaderTypography? _typography;
    private LoadDocumentMessage? _pendingLoad;

    public event EventHandler<ReaderProtocolMessage>? MessageReceived;

    public event EventHandler? PageLoadFailed;

    public bool IsReady => _isReady;

    public void Attach(IReaderHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        if (ReferenceEquals(_host, host))
        {
            return;
        }

        Detach();
        _host = host;
        _isReady = false;
        host.RawMessageReceived += OnRawMessageReceived;
        host.PageLoadFailed += OnHostPageLoadFailed;
        AppLog.Info("Reader bridge attached to WebView host");
    }

    public void Detach()
    {
        if (_host is null)
        {
            return;
        }

        _host.RawMessageReceived -= OnRawMessageReceived;
        _host.PageLoadFailed -= OnHostPageLoadFailed;
        _host = null;
        _isReady = false;
        AppLog.Info("Reader bridge detached from WebView host");
    }

    public void ResetForNewPage()
    {
        _isReady = false;
        AppLog.Debug("Reader bridge reset for new page");
    }

    public async Task SendThemeAsync(ThemeSnapshot theme, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(theme);
        _theme = theme;
        if (CanSend)
        {
            await SendThemeCoreAsync(theme, cancellationToken).ConfigureAwait(true);
        }
    }

    public async Task SendTypographyAsync(ReaderTypography typography, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(typography);
        _typography = typography;
        if (CanSend)
        {
            await SendTypographyCoreAsync(typography, cancellationToken).ConfigureAwait(true);
        }
    }

    public async Task LoadDocumentAsync(string docId, long requestId, string? fragment, CancellationToken cancellationToken = default, bool preserveScroll = false)
    {
        var message = new LoadDocumentMessage(docId, requestId, fragment, preserveScroll);
        _pendingLoad = message;
        if (CanSend)
        {
            await SendLoadCoreAsync(message, cancellationToken).ConfigureAwait(true);
        }
    }

    public async Task ScrollToHeadingAsync(string headingId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(headingId) || headingId.Length > BaseData.MaxOutlineTextLength || !CanSend)
        {
            return;
        }

        await InvokeEnvelopeAsync(new { type = "scrollToHeading", id = headingId }, cancellationToken).ConfigureAwait(true);
    }

    public async Task SendClipboardResultAsync(long requestId, bool success, CancellationToken cancellationToken = default)
    {
        if (!CanSend)
        {
            return;
        }

        await InvokeEnvelopeAsync(new { type = "clipboardResult", requestId, success }, cancellationToken).ConfigureAwait(true);
    }

    public Task SendPreviewUpdateAsync(string markdown, CancellationToken cancellationToken = default)
    {
        if (!CanSend)
        {
            return Task.CompletedTask;
        }

        return InvokeEnvelopeAsync(new { type = "previewUpdate", markdown }, cancellationToken);
    }

    public Task SendEditModeAsync(bool enabled, CancellationToken cancellationToken = default)
    {
        if (!CanSend)
        {
            return Task.CompletedTask;
        }

        return InvokeEnvelopeAsync(new { type = "editModeChanged", enabled }, cancellationToken);
    }

    public Task SendPreviewScrollRatioAsync(double ratio, CancellationToken cancellationToken = default)
    {
        if (!CanSend)
        {
            return Task.CompletedTask;
        }

        return InvokeEnvelopeAsync(new { type = "previewScrollRatio", ratio = Math.Clamp(ratio, 0d, 1d) }, cancellationToken);
    }

    private bool CanSend => _host is { IsAvailable: true } && _isReady;

    private async Task CompleteHandshakeAsync()
    {
        _isReady = true;
        try
        {
            if (_theme is not null)
            {
                await SendThemeCoreAsync(_theme, CancellationToken.None).ConfigureAwait(true);
            }

            if (_typography is not null)
            {
                await SendTypographyCoreAsync(_typography, CancellationToken.None).ConfigureAwait(true);
            }

            if (_pendingLoad is not null)
            {
                await SendLoadCoreAsync(_pendingLoad, CancellationToken.None).ConfigureAwait(true);
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("Reader handshake failed while flushing pending messages", ex);
            _isReady = false;
            PageLoadFailed?.Invoke(this, EventArgs.Empty);
            return;
        }

        AppLog.Info("Reader bridge handshake completed");
        MessageReceived?.Invoke(this, new ReadyMessage(BaseData.ProtocolVersion));
    }

    private Task SendThemeCoreAsync(ThemeSnapshot theme, CancellationToken cancellationToken)
    {
        return InvokeEnvelopeAsync(
            new { type = "themeChanged", theme = theme.Theme, isDark = theme.IsDark, tokens = theme.Tokens },
            cancellationToken);
    }

    private Task SendTypographyCoreAsync(ReaderTypography typography, CancellationToken cancellationToken)
    {
        return InvokeEnvelopeAsync(
            new
            {
                type = "typographyChanged",
                fontSize = typography.FontSize,
                fontFamily = typography.FontFamily,
                lineHeight = typography.LineHeight,
                readingWidth = typography.ReadingWidth == ReadingWidthMode.Comfortable ? "comfortable" : "fluid",
            },
            cancellationToken);
    }

    private Task SendLoadCoreAsync(LoadDocumentMessage message, CancellationToken cancellationToken)
    {
        return InvokeEnvelopeAsync(
            new { type = "loadDocument", docId = message.DocId, requestId = message.RequestId, fragment = message.Fragment, preserveScroll = message.PreserveScroll },
            cancellationToken);
    }

    private async Task InvokeEnvelopeAsync(object envelope, CancellationToken cancellationToken)
    {
        if (_host is null)
        {
            return;
        }

        var json = JsonSerializer.Serialize(envelope, JsonOptions);
        var script = $"window.markdownReader && window.markdownReader.receive({json});";
        try
        {
            await _host.InvokeScriptAsync(script, cancellationToken).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            AppLog.Error("Failed to invoke script in reader WebView", ex);
            throw;
        }
    }

    private void OnHostPageLoadFailed(object? sender, EventArgs e)
    {
        AppLog.Error("Reader host reported page load failure");
        _isReady = false;
        PageLoadFailed?.Invoke(this, EventArgs.Empty);
    }

    private void OnRawMessageReceived(object? sender, string raw)
    {
        if (string.IsNullOrWhiteSpace(raw) || raw.Length > BaseData.MaxInboundMessageBytes)
        {
            return;
        }

        try
        {
            using var document = JsonDocument.Parse(raw);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return;
            }

            var type = GetOptionalString(root, "type");
            if (string.IsNullOrEmpty(type))
            {
                return;
            }

            switch (type)
            {
                case "ready":
                    if (root.TryGetProperty("protocolVersion", out var versionValue)
                        && versionValue.ValueKind == JsonValueKind.Number
                        && versionValue.TryGetInt32(out var version)
                        && version == BaseData.ProtocolVersion)
                    {
                        _ = CompleteHandshakeAsync();
                    }
                    else
                    {
                        AppLog.Error("Reader protocol version mismatch or missing protocolVersion in ready message");
                        PageLoadFailed?.Invoke(this, EventArgs.Empty);
                    }

                    break;
                case "outlineChanged":
                    HandleOutlineChanged(root);
                    break;
                case "activeHeadingChanged":
                    HandleActiveHeadingChanged(root);
                    break;
                case "renderCompleted":
                    HandleRenderCompleted(root);
                    break;
                case "renderFailed":
                    HandleRenderFailed(root);
                    break;
                case "openLink":
                    HandleOpenLink(root);
                    break;
                case "copyText":
                    HandleCopyText(root);
                    break;
                case "clientError":
                    HandleClientError(root);
                    break;
                case "editorScrollSync":
                    HandleEditorScrollSync(root);
                    break;
                case "saveRequested":
                    MessageReceived?.Invoke(this, new SaveRequestedMessage());
                    break;
            }
        }
        catch (JsonException ex)
        {
            AppLog.Error("Failed to parse bridge message from reader page", ex);
            // Malformed bridge messages are ignored; the page reports real failures via renderFailed/clientError.
        }
    }

    private void HandleOutlineChanged(JsonElement root)
    {
        if (!TryGetIdentifier(root, "docId", out var docId) || !TryGetRequestId(root, out var requestId))
        {
            return;
        }

        if (!root.TryGetProperty("items", out var itemsValue) || itemsValue.ValueKind != JsonValueKind.Array)
        {
            return;
        }

        var items = new List<OutlineItem>();
        foreach (var element in itemsValue.EnumerateArray())
        {
            if (items.Count >= BaseData.MaxOutlineItems)
            {
                break;
            }

            if (element.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            var id = GetOptionalString(element, "id");
            var text = GetOptionalString(element, "text");
            if (string.IsNullOrWhiteSpace(id) || text is null)
            {
                continue;
            }

            if (!element.TryGetProperty("level", out var levelValue)
                || levelValue.ValueKind != JsonValueKind.Number
                || !levelValue.TryGetInt32(out var level))
            {
                continue;
            }

            level = Math.Clamp(level, 1, 6);
            items.Add(new OutlineItem(Truncate(id, BaseData.MaxOutlineTextLength), level, Truncate(text, BaseData.MaxOutlineTextLength)));
        }

        MessageReceived?.Invoke(this, new OutlineChangedMessage(docId, requestId, items));
    }

    private void HandleActiveHeadingChanged(JsonElement root)
    {
        if (!TryGetIdentifier(root, "docId", out var docId))
        {
            return;
        }

        string? id = null;
        if (root.TryGetProperty("id", out var idValue))
        {
            if (idValue.ValueKind == JsonValueKind.String)
            {
                id = Truncate(idValue.GetString() ?? string.Empty, BaseData.MaxOutlineTextLength);
            }
            else if (idValue.ValueKind != JsonValueKind.Null)
            {
                return;
            }
        }

        MessageReceived?.Invoke(this, new ActiveHeadingChangedMessage(docId, id));
    }

    private void HandleRenderCompleted(JsonElement root)
    {
        if (!TryGetIdentifier(root, "docId", out var docId) || !TryGetRequestId(root, out var requestId))
        {
            return;
        }

        long durationMs = 0;
        if (root.TryGetProperty("durationMs", out var durationValue)
            && durationValue.ValueKind == JsonValueKind.Number
            && durationValue.TryGetInt64(out var parsedDuration))
        {
            durationMs = Math.Max(0, parsedDuration);
        }

        MessageReceived?.Invoke(this, new RenderCompletedMessage(docId, requestId, durationMs));
    }

    private void HandleRenderFailed(JsonElement root)
    {
        if (!TryGetIdentifier(root, "docId", out var docId) || !TryGetRequestId(root, out var requestId))
        {
            return;
        }

        var message = GetOptionalString(root, "message") ?? UiText.DocumentRenderFailed;
        MessageReceived?.Invoke(this, new RenderFailedMessage(docId, requestId, Truncate(message, 2048)));
    }

    private void HandleOpenLink(JsonElement root)
    {
        var href = GetOptionalString(root, "href");
        if (string.IsNullOrWhiteSpace(href) || href.Length > BaseData.MaxHrefLength)
        {
            return;
        }

        MessageReceived?.Invoke(this, new OpenLinkMessage(href));
    }

    private void HandleCopyText(JsonElement root)
    {
        if (!TryGetRequestId(root, out var requestId) || !root.TryGetProperty("text", out var textValue)
            || textValue.ValueKind != JsonValueKind.String)
        {
            return;
        }

        var text = textValue.GetString();
        if (text is null || text.Length > BaseData.MaxClipboardTextLength)
        {
            return;
        }

        MessageReceived?.Invoke(this, new CopyTextMessage(requestId, text));
    }

    private void HandleClientError(JsonElement root)
    {
        var message = GetOptionalString(root, "message");
        if (!string.IsNullOrWhiteSpace(message))
        {
            MessageReceived?.Invoke(this, new ClientErrorMessage(Truncate(message, 2048)));
        }
    }

    private void HandleEditorScrollSync(JsonElement root)
    {
        double? ratio = null;
        if (root.TryGetProperty("ratio", out var ratioValue)
            && ratioValue.ValueKind == JsonValueKind.Number
            && ratioValue.TryGetDouble(out var r) && double.IsFinite(r))
        {
            ratio = Math.Clamp(r, 0d, 1d);
        }

        double? line = null;
        if (root.TryGetProperty("line", out var lineValue)
            && lineValue.ValueKind == JsonValueKind.Number
            && lineValue.TryGetDouble(out var l) && double.IsFinite(l))
        {
            line = Math.Clamp(l, 0, 10_000_000);
        }

        if (ratio.HasValue || line.HasValue)
        {
            MessageReceived?.Invoke(this, new EditorScrollSyncMessage(ratio, line));
        }
    }

    private static bool TryGetIdentifier(JsonElement root, string name, out string value)
    {
        value = string.Empty;
        var raw = GetOptionalString(root, name);
        if (string.IsNullOrWhiteSpace(raw) || raw.Length > 128)
        {
            return false;
        }

        value = raw;
        return true;
    }

    private static bool TryGetRequestId(JsonElement root, out long requestId)
    {
        requestId = 0;
        return root.TryGetProperty("requestId", out var value)
            && value.ValueKind == JsonValueKind.Number
            && value.TryGetInt64(out requestId)
            && requestId >= 0;
    }

    private static string? GetOptionalString(JsonElement root, string name)
    {
        return root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
    }

    private static string Truncate(string value, int maxLength)
    {
        return value.Length <= maxLength ? value : value[..maxLength];
    }
}
