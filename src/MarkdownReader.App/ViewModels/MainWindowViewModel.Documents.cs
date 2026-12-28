using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Threading;
using MarkdownReader.App.Common;
using MarkdownReader.App.Models;
using MarkdownReader.Core.Models;
using MarkdownReader.Core.Models.Protocol;

namespace MarkdownReader.App.ViewModels;

public sealed partial class MainWindowViewModel
{
    private long _requestId;
    private long _pageReloadSequence;
    private bool _readerPageNavigated;
    private long _startingRequestId;
    private CancellationTokenSource? _openLoadCts;
    private CancellationTokenSource? _readyTimeoutCts;
    private string? _rootPath;
    private string? _currentDocumentPath;
    public string? CurrentDocumentFullPath => _currentDocumentPath;
    private string? _lastAttemptedDocumentPath;
    private string? _currentFragment;
    private string _lastError = string.Empty;
    private int _clientErrorCount;

    public async Task OpenFolderAsync(Window owner)
    {
        string? selected;
        try
        {
            selected = await _folderPicker.PickFolderAsync(owner);
        }
        catch (Exception ex)
        {
            AppLog.Error("Folder picker failed", ex);
            selected = null;
        }

        if (string.IsNullOrWhiteSpace(selected))
        {
            AppLog.Debug("Folder selection canceled");
            return;
        }

        if (!await ConfirmBeforeLosingChangesAsync())
        {
            AppLog.Info("Folder switch canceled due to unsaved changes");
            return;
        }

        AppLog.Info($"Folder selected: {selected}");
        if (!await TryOpenFolderCoreAsync(selected, isAuto: false))
        {
            AppLog.Error($"Failed to open folder: {selected}; reason: {Explorer.LastError ?? "unknown"}");
            ShowNotice(Explorer.LastError ?? UiText.FolderOpenFailed);
        }
    }

    public async Task ExecuteStatePrimaryAsync(Window owner)
    {
        AppLog.Info($"State primary action: {_primaryAction}");
        if ((_primaryAction == StatePrimaryAction.RetryDocument || _primaryAction == StatePrimaryAction.RetryReader)
            && !string.IsNullOrWhiteSpace(_lastAttemptedDocumentPath))
        {
            await OpenDocumentAsync(_lastAttemptedDocumentPath, _currentFragment);
            return;
        }

        await OpenFolderAsync(owner);
    }

    public async Task ActivateExplorerItemAsync(FileTreeNodeViewModel node)
    {
        if (node.IsDirectory)
        {
            try
            {
                await Explorer.ToggleFolderAsync(node);
            }
            catch (Exception ex)
            {
                AddDiagnostic($"toggle folder failed: {ex.Message}");
                AppLog.Error($"Toggle folder failed: {node.FullPath}", ex);
                ShowNotice(UiText.FolderOpenFailed);
            }

            return;
        }

        await OpenDocumentAsync(node.FullPath, null);
    }

    public async Task OpenDocumentAsync(string path, string? fragment, bool preserveScroll = false, bool skipDirtyCheck = false)
    {
        if (!skipDirtyCheck && IsDirty)
        {
            if (!await ConfirmBeforeLosingChangesAsync())
            {
                AppLog.Info($"Document switch canceled by user (unsaved changes): {path}");
                return;
            }
        }

        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        _lastAttemptedDocumentPath = path;
        _currentDocumentPath = path;
        CanOpenContainingFolder = true;
        _currentFragment = fragment;
        var requestId = ++_requestId;
        AppLog.Info($"Opening document: {path} (requestId={requestId})");
        _startingRequestId = 0;
        StopReadyTimeout();

        _openLoadCts?.Cancel();
        _openLoadCts?.Dispose();
        var loadCts = new CancellationTokenSource();
        _openLoadCts = loadCts;

        Outline.ResetForLoading();
        Explorer.SetSelectedPath(path);
        UpdateWindowTitle(path);

        DocumentContent document;
        try
        {
            document = await _documentService.LoadAsync(path, loadCts.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            AppLog.Error($"Failed to load document: {path}", ex);
            if (requestId == _requestId)
            {
                EnterDocumentError(UiText.DocumentLoadFailed, ex.Message);
            }

            return;
        }

        if (loadCts.IsCancellationRequested || requestId != _requestId)
        {
            return;
        }

        RecordRecentFile(path);
        SyncEditorOnDocumentLoaded(document);
        _readerServer.SetDocument(document);
        var docId = _readerServer.CurrentDocumentId;
        if (string.IsNullOrEmpty(docId))
        {
            EnterDocumentError(UiText.DocumentLoadFailed, "文档标识缺失");
            return;
        }

        if (ReaderHostState == ReaderHostState.Active && _bridge.IsReady)
        {
            AppLog.Info($"Loading document into active reader page: docId={docId}, requestId={requestId}, preserveScroll={preserveScroll}");
            try
            {
                await _bridge.LoadDocumentAsync(docId, requestId, fragment, loadCts.Token, preserveScroll);
            }
            catch (Exception ex)
            {
                AppLog.Error($"Failed to request document render while reader active: {path}", ex);
                if (requestId == _requestId)
                {
                    EnterReaderFault(UiText.DocumentRenderFailed, ex.Message);
                }
            }

            return;
        }

        if (ReaderHostState == ReaderHostState.Starting)
        {
            AppLog.Info($"Reader page is still starting; updating pending load: docId={docId}, requestId={requestId}");
            try
            {
                await _bridge.LoadDocumentAsync(docId, requestId, fragment, loadCts.Token, preserveScroll);
            }
            catch (Exception ex)
            {
                AppLog.Error("Failed to update pending document load while starting", ex);
            }

            if (requestId == _requestId)
            {
                _startingRequestId = requestId;
                StateMessage = document.FileName;
                StateDetail = document.FullPath;
                StartReadyTimeout(requestId);
            }

            return;
        }

        await StartReaderAndLoadAsync(document, docId, requestId, fragment);
    }

    public async Task ScrollToOutlineHeadingAsync(string headingId)
    {
        if (string.IsNullOrWhiteSpace(headingId) || ReaderHostState != ReaderHostState.Active)
        {
            return;
        }

        try
        {
            await _bridge.ScrollToHeadingAsync(headingId);
        }
        catch (Exception ex)
        {
            AddDiagnostic($"scroll to heading failed: {ex.Message}");
            AppLog.Error($"Scroll to heading failed: {headingId}", ex);
        }
    }

    public async Task OpenCurrentDocumentFolderAsync()
    {
        var path = _currentDocumentPath;
        if (string.IsNullOrWhiteSpace(path))
        {
            AppLog.Debug("Open containing folder skipped: no current document");
            return;
        }

        AppLog.Info($"Opening containing folder for: {path}");
        if (await _platformLauncher.OpenContainingFolderAsync(path))
        {
            return;
        }

        AppLog.Error($"Failed to open containing folder for: {path}");
        var directory = Path.GetDirectoryName(path);
        var message = !string.IsNullOrEmpty(directory) && Directory.Exists(directory)
            ? UiText.RevealContainingFolderFailed
            : UiText.RevealContainingFolderUnavailable;
        ShowNotice(message);
    }

    public async Task RefreshCurrentDocumentAsync()
    {
        var path = _currentDocumentPath;
        if (string.IsNullOrWhiteSpace(path))
        {
            AppLog.Info("Refresh current document skipped: no current document");
            return;
        }

        AppLog.Info($"Refreshing current document from disk: {path}");
        if (!File.Exists(path))
        {
            ShowNotice(UiText.DocumentLoadFailed);
            return;
        }

        await OpenDocumentAsync(path, null, preserveScroll: true);
    }

    public async Task RefreshExplorerAsync()
    {
        if (!Explorer.HasRoot)
        {
            AppLog.Info("Refresh file tree skipped: no root folder opened");
            return;
        }

        if (!await Explorer.RefreshRootAsync())
        {
            ShowNotice(Explorer.LastError ?? UiText.FolderOpenFailed);
            return;
        }

        Explorer.SetSelectedPath(_currentDocumentPath);
    }

    private async Task<bool> TryOpenFolderCoreAsync(string path, bool isAuto)
    {
        if (!await Explorer.TryLoadRootAsync(path))
        {
            AppLog.Error($"Folder load failed: {path}; reason: {Explorer.LastError ?? "unknown"}");
            return false;
        }

        if (Explorer.RootPath is null)
        {
            AppLog.Error($"Folder load returned empty root path: {path}");
            return false;
        }

        CancelDocumentOperations();
        _rootPath = Explorer.RootPath;
        _currentDocumentPath = null;
        CanOpenContainingFolder = false;
        _lastAttemptedDocumentPath = null;
        _currentFragment = null;
        UpdateWindowTitle(null);
        _readerServer.SetDocument(null);
        _readerServer.SetRoot(_rootPath);
        _settings.LastFolderPath = _rootPath;
        ScheduleSettingsSave();
        Explorer.SetSelectedPath(null);
        Outline.ResetForNoDocument();
        EnterDormantState();
        RecordRecentFolder(_rootPath);
        AppLog.Info($"Opened folder: {_rootPath} (visibleNodes={Explorer.VisibleNodes.Count}, empty={Explorer.IsRootEmpty})");
        return true;
    }

    private void CancelDocumentOperations()
    {
        _requestId++;
        _startingRequestId = 0;
        StopReadyTimeout();
        _openLoadCts?.Cancel();
        _openLoadCts?.Dispose();
        _openLoadCts = null;
    }

    private async Task StartReaderAndLoadAsync(DocumentContent document, string docId, long requestId, string? fragment)
    {
        try
        {
            await EnsureServerStartedAsync();
        }
        catch (Exception ex)
        {
            AppLog.Error("Reader server start failed before opening document", ex);
            if (requestId == _requestId)
            {
                EnterReaderFault(UiText.StartReaderFailed, ex.Message);
            }

            return;
        }

        if (_readerHost is null || _readerServer.BaseUri is null)
        {
            AppLog.Error("Reader host or server base URI is unavailable");
            EnterReaderFault(UiText.StartReaderFailed, UiText.WebViewUnavailable);
            return;
        }

        var basePageUri = new Uri(_readerServer.BaseUri, BaseData.ReaderPagePath);
        var pageUri = _readerPageNavigated
            ? new Uri($"{basePageUri.AbsoluteUri}?reload={(++_pageReloadSequence)}")
            : basePageUri;
        _readerPageNavigated = true;
        AppLog.Info($"Starting reader page: docId={docId}, requestId={requestId}, uri={pageUri}");
        ReaderHostState = ReaderHostState.Starting;
        IsStateViewVisible = false;
        IsWebViewVisible = true;
        IsStateSecondaryVisible = false;
        StateTitle = UiText.StateStartingTitle;
        StateMessage = document.FileName;
        StateDetail = document.FullPath;
        StatePrimaryText = UiText.Retry;
        _primaryAction = StatePrimaryAction.RetryDocument;
        _startingRequestId = requestId;

        try
        {
            _bridge.ResetForNewPage();
            await _bridge.SendThemeAsync(_themeService.GetSnapshot(_themeService.Current));
            await _bridge.SendTypographyAsync(Typography.ToTypography());
            await _bridge.LoadDocumentAsync(docId, requestId, fragment);
            StartReadyTimeout(requestId);
            await _readerHost.OpenPageAsync(pageUri);
        }
        catch (Exception ex)
        {
            AppLog.Error("Failed to start reader page or navigate WebView", ex);
            if (requestId == _requestId)
            {
                StopReadyTimeout();
                EnterReaderFault(UiText.StartReaderFailed, ex.Message);
            }
        }
    }

    private void EnterDormantState()
    {
        StopReadyTimeout();
        _startingRequestId = 0;
        var keepReaderAlive = ReaderHostState == ReaderHostState.Active && _bridge.IsReady;
        if (!keepReaderAlive)
        {
            ReaderHostState = ReaderHostState.Dormant;
        }

        AppLog.Info($"Entered dormant view state (readerPageKept={keepReaderAlive}, hostState={ReaderHostState})");
        IsWebViewVisible = false;
        IsStateViewVisible = true;
        IsStateSecondaryVisible = false;
        _primaryAction = StatePrimaryAction.OpenFolder;
        StateDetail = _rootPath ?? string.Empty;

        if (_rootPath is null)
        {
            StateTitle = UiText.WelcomeTitle;
            StateMessage = UiText.WelcomeMessage;
            StatePrimaryText = UiText.OpenFolder;
        }
        else if (Explorer.IsRootEmpty)
        {
            StateTitle = UiText.EmptyFolderTitle;
            StateMessage = UiText.EmptyFolderMessage;
            StatePrimaryText = UiText.ChangeFolder;
        }
        else
        {
            StateTitle = UiText.EmptyReadyTitle;
            StateMessage = UiText.EmptyNoDocument;
            StatePrimaryText = UiText.ChangeFolder;
        }
    }

    private void EnterDocumentError(string title, string message)
    {
        StopReadyTimeout();
        _startingRequestId = 0;
        _lastError = $"{title}: {message}";
        AddDiagnostic(_lastError);
        AppLog.Error($"Document error view: {title}: {message}");

        ReaderHostState = ReaderHostState.Faulted;
        IsWebViewVisible = false;
        IsStateViewVisible = true;
        IsStateSecondaryVisible = true;
        StateTitle = title;
        StateMessage = message;
        StateDetail = _lastAttemptedDocumentPath ?? _rootPath ?? string.Empty;
        StatePrimaryText = UiText.Retry;
        _primaryAction = StatePrimaryAction.RetryDocument;
        Outline.ResetForNoDocument();
    }

    private void EnterReaderFault(string title, string message)
    {
        StopReadyTimeout();
        _startingRequestId = 0;
        _lastError = $"{title}: {message}";
        AddDiagnostic(_lastError);
        AppLog.Error($"Reader fault view: {title}: {message}");

        ReaderHostState = ReaderHostState.Faulted;
        IsWebViewVisible = false;
        IsStateViewVisible = true;
        IsStateSecondaryVisible = true;
        StateTitle = title;
        StateMessage = message;
        StateDetail = _lastAttemptedDocumentPath ?? _rootPath ?? string.Empty;
        Outline.ResetForNoDocument();
        if (string.IsNullOrWhiteSpace(_lastAttemptedDocumentPath))
        {
            _primaryAction = StatePrimaryAction.OpenFolder;
            StatePrimaryText = UiText.OpenFolder;
        }
        else
        {
            _primaryAction = StatePrimaryAction.RetryDocument;
            StatePrimaryText = UiText.Retry;
        }
    }

    private void UpdateWindowTitle(string? documentPath)
    {
        var fileName = string.IsNullOrWhiteSpace(documentPath) ? UiText.WindowTitleDefault : Path.GetFileName(documentPath);
        Title = IsDirty && !string.IsNullOrWhiteSpace(documentPath) ? fileName + " *" : fileName;
        OnPropertyChanged(nameof(CurrentDocumentFullPath));
    }

    private void StartReadyTimeout(long requestId)
    {
        StopReadyTimeout();
        var cts = new CancellationTokenSource();
        _readyTimeoutCts = cts;
        _ = WaitForReadyTimeoutAsync(requestId, cts.Token);
    }

    private void StopReadyTimeout()
    {
        _readyTimeoutCts?.Cancel();
        _readyTimeoutCts?.Dispose();
        _readyTimeoutCts = null;
    }

    private async Task WaitForReadyTimeoutAsync(long requestId, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(BaseData.ReaderReadyTimeoutMs, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        Dispatcher.UIThread.Post(() =>
        {
            if (ReaderHostState == ReaderHostState.Starting && _startingRequestId == requestId)
            {
                AppLog.Error($"Reader page ready timeout after {BaseData.ReaderReadyTimeoutMs}ms (requestId={requestId})");
                EnterReaderFault(UiText.StateReaderFaultTitle, UiText.ReaderInitTimeout);
            }
        });
    }
}
