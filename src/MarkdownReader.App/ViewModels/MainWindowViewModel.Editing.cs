using MarkdownReader.App.Common;
using MarkdownReader.App.Models;
using MarkdownReader.Core.Models;

namespace MarkdownReader.App.ViewModels;

public sealed partial class MainWindowViewModel
{
    private bool _isEditMode;
    private bool _isDirty;
    private string _editorText = string.Empty;
    private string _savedBaselineText = string.Empty;
    private string _currentDocumentEncoding = "utf-8";
    private CancellationTokenSource? _previewDebounceCts;
    private DateTime _ignorePreviewScrollUntilUtc = DateTime.MinValue;
    private double _latestEditorScrollRatio;
    private bool _editorScrollFlushActive;

    public bool IsEditMode
    {
        get => _isEditMode;
        private set
        {
            if (SetProperty(ref _isEditMode, value))
            {
                OnPropertyChanged(nameof(IsEditorVisible));
                OnPropertyChanged(nameof(EditToggleTooltip));
            }
        }
    }

    public bool IsEditorVisible => IsEditMode;

    public string EditToggleTooltip => IsEditMode ? "退出编辑（回到预览）" : "编辑 Markdown（边改边看）";

    public bool IsDirty
    {
        get => _isDirty;
        private set => SetProperty(ref _isDirty, value);
    }

    public string EditorText
    {
        get => _editorText;
        set
        {
            value ??= string.Empty;
            if (!SetProperty(ref _editorText, value))
            {
                return;
            }

            SetDirty(!string.Equals(_editorText, _savedBaselineText, StringComparison.Ordinal));
            SchedulePreviewDebounce();
        }
    }

    public int EditorLineCount => Math.Max(1, _editorText.Count(c => c == '\n') + 1);

    public Func<Task<SavePromptResult>>? SavePromptHandler { get; set; }

    public event EventHandler<double>? ScrollEditorToRatioRequested;

    public async Task ToggleEditModeAsync()
    {
        if (!IsEditMode)
        {
            EnterEditMode();
            return;
        }

        await RequestExitEditModeAsync();
    }

    public async Task RequestExitEditModeAsync()
    {
        if (!IsEditMode)
        {
            return;
        }

        if (!await ConfirmBeforeLosingChangesAsync())
        {
            AppLog.Info("Exit edit mode canceled by user");
            return;
        }

        _previewDebounceCts?.Cancel();
        IsEditMode = false;
        try
        {
            await _bridge.SendEditModeAsync(false);
        }
        catch (Exception ex)
        {
            AppLog.Error("Failed to notify reader edit mode off", ex);
        }

        UpdateWindowTitle(_currentDocumentPath);
        AppLog.Info("Exited edit mode");
    }

    public async Task<bool> ConfirmBeforeLosingChangesAsync()
    {
        if (!IsDirty)
        {
            return true;
        }

        if (SavePromptHandler is null)
        {
            AppLog.Error("Save prompt handler not attached; blocking change loss");
            return false;
        }

        var choice = await SavePromptHandler();
        AppLog.Info($"Unsaved changes prompt result: {choice}");
        switch (choice)
        {
            case SavePromptResult.Save:
                return await SaveCurrentDocumentAsync();
            case SavePromptResult.Discard:
                _editorText = _savedBaselineText;
                OnPropertyChanged(nameof(EditorText));
                SetDirty(false);
                if (IsEditMode && _bridge.IsReady)
                {
                    await SafeSendPreviewAsync(_savedBaselineText);
                }

                return true;
            default:
                return false;
        }
    }

    public async Task<bool> SaveCurrentDocumentAsync()
    {
        if (string.IsNullOrWhiteSpace(_currentDocumentPath) || !File.Exists(_currentDocumentPath))
        {
            ShowNotice(UiText.DocumentLoadFailed);
            return false;
        }

        try
        {
            await _documentService.SaveAsync(_currentDocumentPath, _editorText, _currentDocumentEncoding);
            _savedBaselineText = _editorText;
            SetDirty(false);
            UpdateWindowTitle(_currentDocumentPath);
            ShowNotice(UiText.DocumentSaved);
            AppLog.Info($"Document saved to disk: {_currentDocumentPath} (encoding={_currentDocumentEncoding})");
            return true;
        }
        catch (Exception ex)
        {
            AppLog.Error($"Failed to save document: {_currentDocumentPath}", ex);
            ShowNotice(UiText.SaveFailed);
            return false;
        }
    }

    public void NotifyEditorScrolledByUser(double ratio)
    {
        if (!IsEditMode)
        {
            return;
        }

        _latestEditorScrollRatio = Math.Clamp(ratio, 0, 1);
        if (_editorScrollFlushActive)
        {
            return;
        }

        _editorScrollFlushActive = true;
        _ = FlushEditorScrollAsync();
    }

    private async Task FlushEditorScrollAsync()
    {
        try
        {
            while (IsEditMode)
            {
                var ratio = _latestEditorScrollRatio;
                await SafeSendScrollPreviewAsync(ratio);
                await Task.Delay(32);
                if (Math.Abs(_latestEditorScrollRatio - ratio) < 0.0005)
                {
                    break;
                }
            }
        }
        finally
        {
            _editorScrollFlushActive = false;
        }
    }

    private void EnterEditMode()
    {
        if (string.IsNullOrWhiteSpace(_currentDocumentPath))
        {
            return;
        }

        _editorText = _savedBaselineText;
        OnPropertyChanged(nameof(EditorText));
        SetDirty(false);
        IsEditMode = true;
        _ = SafeEnterBridgeEditAsync();
        AppLog.Info($"Entered edit mode for: {_currentDocumentPath}");
    }

    private void LoadSavedTextIntoState(string text, string encodingName)
    {
        _savedBaselineText = text;
        _editorText = text;
        _currentDocumentEncoding = string.IsNullOrWhiteSpace(encodingName) ? "utf-8" : encodingName;
        _previewDebounceCts?.Cancel();
        OnPropertyChanged(nameof(EditorText));
        SetDirty(false);
    }

    private void SetDirty(bool value)
    {
        if (IsDirty != value)
        {
            IsDirty = value;
            UpdateWindowTitle(_currentDocumentPath);
        }
    }

    private void SchedulePreviewDebounce()
    {
        if (!IsEditMode)
        {
            return;
        }

        _previewDebounceCts?.Cancel();
        _previewDebounceCts?.Dispose();
        var cts = new CancellationTokenSource();
        _previewDebounceCts = cts;
        _ = DebouncePreviewAsync(cts.Token);
    }

    private async Task DebouncePreviewAsync(CancellationToken token)
    {
        try
        {
            await Task.Delay(300, token);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (IsEditMode && !token.IsCancellationRequested)
        {
            await SafeSendPreviewAsync(_editorText, token);
        }
    }

    private async Task SafeSendPreviewAsync(string markdown, CancellationToken token = default)
    {
        try
        {
            _ignorePreviewScrollUntilUtc = DateTime.UtcNow.AddMilliseconds(200);
            await _bridge.SendPreviewUpdateAsync(markdown, token);
        }
        catch (Exception ex)
        {
            AppLog.Error("Failed to send preview update", ex);
        }
    }

    private async Task SafeSendScrollPreviewAsync(double ratio)
    {
        try
        {
            await _bridge.SendPreviewScrollRatioAsync(ratio);
        }
        catch (Exception ex)
        {
            AppLog.Error("Failed to send preview scroll sync", ex);
        }
    }

    private async Task SafeEnterBridgeEditAsync()
    {
        try
        {
            await _bridge.SendEditModeAsync(true);
        }
        catch (Exception ex)
        {
            AppLog.Error("Failed to notify reader edit mode on", ex);
        }
    }

    private void HandlePreviewScrollSync(double? ratio, double? line)
    {
        if (!IsEditMode || DateTime.UtcNow < _ignorePreviewScrollUntilUtc)
        {
            return;
        }

        double targetRatio;
        if (ratio.HasValue && double.IsFinite(ratio.Value))
        {
            targetRatio = Math.Clamp(ratio.Value, 0, 1);
        }
        else if (line.HasValue && double.IsFinite(line.Value))
        {
            targetRatio = Math.Clamp(line.Value / Math.Max(1, EditorLineCount - 1), 0, 1);
        }
        else
        {
            return;
        }

        ScrollEditorToRatioRequested?.Invoke(this, targetRatio);
    }

    private void SyncEditorOnDocumentLoaded(DocumentContent document)
    {
        LoadSavedTextIntoState(document.Text, document.EncodingName);
        if (IsEditMode)
        {
            _ignorePreviewScrollUntilUtc = DateTime.UtcNow.AddMilliseconds(300);
            ScrollEditorToRatioRequested?.Invoke(this, 0);
        }
    }

    private async Task ResyncEditAfterBridgeReadyAsync()
    {
        if (!IsEditMode)
        {
            return;
        }

        await SafeEnterBridgeEditAsync();
        await SafeSendPreviewAsync(_editorText);
    }

    private void CancelEditTimers()
    {
        _latestEditorScrollRatio = 0;
        _previewDebounceCts?.Cancel();
        _previewDebounceCts?.Dispose();
        _previewDebounceCts = null;
    }
}
