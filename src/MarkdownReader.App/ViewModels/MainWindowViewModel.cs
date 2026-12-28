using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
using System.Text;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Media;
using MarkdownReader.App.Common;
using AppBaseData = MarkdownReader.App.Common.BaseData;
using MarkdownReader.App.Interfaces;
using MarkdownReader.App.Models;
using MarkdownReader.Core.Common;
using MarkdownReader.Core.Interfaces;
using MarkdownReader.Core.Models;

namespace MarkdownReader.App.ViewModels;

public sealed partial class MainWindowViewModel : ViewModelBase
{
    private readonly IDocumentService _documentService;
    private readonly ISettingsService _settingsService;
    private readonly IPathResolver _pathResolver;
    private readonly IThemeService _themeService;
    private readonly IReaderBridge _bridge;
    private readonly IReaderAssetServer _readerServer;
    private readonly IFolderPickerService _folderPicker;
    private readonly IPlatformLauncher _platformLauncher;
    private readonly IFontCatalogService _fontCatalog;
    private readonly IRuntimePathProvider _pathProvider;
    private readonly SemaphoreSlim _settingsSaveGate = new(1, 1);
    private readonly List<string> _diagnostics = new();

    private AppSettings _settings = AppSettings.CreateDefault();
    private Window? _ownerWindow;
    private IReaderHost? _readerHost;
    private bool _initialized;
    private bool _shuttingDown;
    private bool _settingsDirty;
    private CancellationTokenSource? _noticeCts;
    private CancellationTokenSource? _settingsSaveCts;
    private string _title = UiText.WindowTitleDefault;
    private bool _isExplorerVisible = true;
    private bool _isOutlineVisible = true;
    private double _explorerWidth = AppBaseData.ExplorerWidthDefault;
    private double _outlineWidth = AppBaseData.OutlineWidthDefault;
    private bool _canOpenContainingFolder;
    private bool _isWebViewVisible;
    private bool _isStateViewVisible = true;
    private string _stateTitle = UiText.AppTitle;
    private string _stateMessage = UiText.WelcomeMessage;
    private string _statePrimaryText = UiText.OpenFolder;
    private string _stateDetail = string.Empty;
    private bool _isStateSecondaryVisible;
    private string _noticeText = string.Empty;
    private bool _isNoticeVisible;
    private ReaderHostState _readerHostState = ReaderHostState.Dormant;
    private StatePrimaryAction _primaryAction = StatePrimaryAction.OpenFolder;

    public MainWindowViewModel(
        IDocumentService documentService,
        ISettingsService settingsService,
        IPathResolver pathResolver,
        IThemeService themeService,
        IReaderBridge bridge,
        IReaderAssetServer readerServer,
        IFolderPickerService folderPicker,
        IPlatformLauncher platformLauncher,
        IFontCatalogService fontCatalog,
        IRuntimePathProvider pathProvider,
        IFilePickerService filePicker,
        IContextMenuService contextMenuService,
        ExplorerViewModel explorer,
        OutlineViewModel outline,
        TypographyViewModel typography)
    {
        _documentService = documentService;
        _settingsService = settingsService;
        _pathResolver = pathResolver;
        _themeService = themeService;
        _bridge = bridge;
        _readerServer = readerServer;
        _folderPicker = folderPicker;
        _platformLauncher = platformLauncher;
        _fontCatalog = fontCatalog;
        _pathProvider = pathProvider;
        _filePicker = filePicker;
        _contextMenuService = contextMenuService;
        Explorer = explorer;
        Outline = outline;
        Typography = typography;
        InitializeThemeOptions();
        PropertyChanged += OnSelfSidebarStateChanged;
    }

    private enum StatePrimaryAction
    {
        OpenFolder,
        RetryDocument,
        RetryReader,
    }

    public ExplorerViewModel Explorer { get; }

    public OutlineViewModel Outline { get; }

    public TypographyViewModel Typography { get; }

    public ObservableCollection<ThemeOptionViewModel> Themes { get; } = new();

    public ThemeKind CurrentTheme => _themeService.Current;

    public ReaderHostState ReaderHostState
    {
        get => _readerHostState;
        private set => SetProperty(ref _readerHostState, value);
    }

    public string Title
    {
        get => _title;
        private set => SetProperty(ref _title, value);
    }

    public bool IsExplorerVisible
    {
        get => _isExplorerVisible;
        private set => SetProperty(ref _isExplorerVisible, value);
    }

    public bool IsOutlineVisible
    {
        get => _isOutlineVisible;
        private set => SetProperty(ref _isOutlineVisible, value);
    }

    public bool CanOpenContainingFolder
    {
        get => _canOpenContainingFolder;
        private set => SetProperty(ref _canOpenContainingFolder, value);
    }

    public double ExplorerWidth
    {
        get => _explorerWidth;
        private set => SetProperty(ref _explorerWidth, value);
    }

    public double OutlineWidth
    {
        get => _outlineWidth;
        private set => SetProperty(ref _outlineWidth, value);
    }

    public bool IsWebViewVisible
    {
        get => _isWebViewVisible;
        private set => SetProperty(ref _isWebViewVisible, value);
    }

    public bool IsStateViewVisible
    {
        get => _isStateViewVisible;
        private set => SetProperty(ref _isStateViewVisible, value);
    }

    public string StateTitle
    {
        get => _stateTitle;
        private set => SetProperty(ref _stateTitle, value);
    }

    public string StateMessage
    {
        get => _stateMessage;
        private set => SetProperty(ref _stateMessage, value);
    }

    public string StatePrimaryText
    {
        get => _statePrimaryText;
        private set => SetProperty(ref _statePrimaryText, value);
    }

    public string StateDetail
    {
        get => _stateDetail;
        private set
        {
            if (SetProperty(ref _stateDetail, value))
            {
                OnPropertyChanged(nameof(HasStateDetail));
            }
        }
    }

    public bool HasStateDetail => !string.IsNullOrEmpty(StateDetail);

    public bool IsStateSecondaryVisible
    {
        get => _isStateSecondaryVisible;
        private set => SetProperty(ref _isStateSecondaryVisible, value);
    }

    public string NoticeText
    {
        get => _noticeText;
        private set => SetProperty(ref _noticeText, value);
    }

    public bool IsNoticeVisible
    {
        get => _isNoticeVisible;
        private set => SetProperty(ref _isNoticeVisible, value);
    }

    public async Task InitializeAsync(Window owner, IReaderHost host)
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;
        AppLog.Info("ViewModel initializing");
        _ownerWindow = owner;
        _readerHost = host;
        host.WebViewDataDirectory = _pathProvider.WebViewDataDirectory;
        _bridge.Attach(host);
        _bridge.MessageReceived += OnBridgeMessage;
        _bridge.PageLoadFailed += OnBridgePageLoadFailed;
        var serverStartTask = _readerServer.StartAsync();

        var loadResult = await _settingsService.LoadAsync();
        _settings = loadResult.Settings;
        InitializeRecentCollections();
        AppLog.Info($"Settings loaded: theme={_settings.Theme}, fontSize={_settings.FontSize}, lineHeight={_settings.LineHeight}, width={_settings.ReadingWidth}, usedDefaults={loadResult.UsedDefaults}");
        if (!string.IsNullOrEmpty(loadResult.Warning))
        {
            AppLog.Info($"Settings warning: {loadResult.Warning}");
        }
        _isExplorerVisible = _settings.IsExplorerVisible;
        _isOutlineVisible = _settings.IsOutlineVisible;
        _explorerWidth = Math.Clamp(_settings.ExplorerWidth, AppBaseData.ExplorerWidthMin, AppBaseData.ExplorerWidthMax);
        _outlineWidth = Math.Clamp(_settings.OutlineWidth, AppBaseData.OutlineWidthMin, AppBaseData.OutlineWidthMax);
        OnPropertyChanged(nameof(IsExplorerVisible));
        OnPropertyChanged(nameof(IsOutlineVisible));
        OnPropertyChanged(nameof(ExplorerWidth));
        OnPropertyChanged(nameof(OutlineWidth));
        LoadLayoutSettings(_settings);

        Typography.Initialize(_settings, _fontCatalog.GetInstalledFontFamilies());
        Typography.Changed += OnTypographyChanged;
        ApplyThemeCore(_settings.Theme, persist: false);
        await _bridge.SendTypographyAsync(Typography.ToTypography());

        if (!string.IsNullOrEmpty(loadResult.Warning))
        {
            ShowNotice(loadResult.Warning);
        }

        try
        {
            await serverStartTask;
            _readerServer.SetTheme(_themeService.GetSnapshot(_themeService.Current));
        }
        catch (Exception ex)
        {
            AddDiagnostic($"reader server start failed: {ex.Message}");
            AppLog.Error("Reader server start failed during initialization", ex);
        }

        var lastFolder = _settings.LastFolderPath;
        if (!string.IsNullOrWhiteSpace(lastFolder) && Directory.Exists(lastFolder)
            && await TryOpenFolderCoreAsync(lastFolder, isAuto: true))
        {
            AppLog.Info($"Restored last folder: {lastFolder}");
            return;
        }

        if (!string.IsNullOrWhiteSpace(lastFolder))
        {
            AppLog.Info($"Last folder is unavailable, ignored: {lastFolder}");
            _settings.LastFolderPath = null;
        }

        Explorer.Clear();
        _rootPath = null;
        EnterDormantState();
        AppLog.Info("ViewModel initialized with welcome state");
    }

    public void SetExplorerWidth(double width)
    {
        var clamped = Math.Clamp(width, AppBaseData.ExplorerWidthMin, AppBaseData.ExplorerWidthMax);
        if (Math.Abs(ExplorerWidth - clamped) < 0.01)
        {
            return;
        }

        ExplorerWidth = clamped;
        _settings.ExplorerWidth = clamped;
        ScheduleSettingsSave();
    }

    public void SetOutlineWidth(double width)
    {
        var clamped = Math.Clamp(width, AppBaseData.OutlineWidthMin, AppBaseData.OutlineWidthMax);
        if (Math.Abs(OutlineWidth - clamped) < 0.01)
        {
            return;
        }

        OutlineWidth = clamped;
        _settings.OutlineWidth = clamped;
        ScheduleSettingsSave();
    }

    public void SelectTheme(ThemeKind theme)
    {
        ApplyThemeCore(theme, persist: true);
    }

    public void DismissNotice()
    {
        _noticeCts?.Cancel();
        IsNoticeVisible = false;
    }

    public async Task CopyDiagnosticsAsync()
    {
        var text = BuildDiagnosticsText();
        var copied = false;
        try
        {
            if (_ownerWindow?.Clipboard is { } clipboard)
            {
                await clipboard.SetTextAsync(text);
                copied = true;
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("Copy diagnostics failed", ex);
            copied = false;
        }

        ShowNotice(copied ? UiText.DiagnosticsCopied : UiText.CopyFailed);
    }

    public async Task ShutdownAsync()
    {
        CancelEditTimers();
        if (_shuttingDown)
        {
            return;
        }

        _shuttingDown = true;
        AppLog.Info("ViewModel shutting down");
        _openLoadCts?.Cancel();
        StopReadyTimeout();
        _noticeCts?.Cancel();
        _settingsSaveCts?.Cancel();
        _bridge.MessageReceived -= OnBridgeMessage;
        _bridge.PageLoadFailed -= OnBridgePageLoadFailed;

        try
        {
            SyncSettingsFromView();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            await _settingsService.SaveAsync(_settings, timeout.Token);
        }
        catch (Exception ex)
        {
            AddDiagnostic($"settings save on shutdown failed: {ex.Message}");
            AppLog.Error("Settings save on shutdown failed", ex);
        }

        try
        {
            await _readerServer.StopAsync();
        }
        catch (Exception ex)
        {
            AddDiagnostic($"reader server stop failed: {ex.Message}");
            AppLog.Error("Reader server stop failed", ex);
        }

        _bridge.Detach();
        AppLog.Info("ViewModel shutdown completed");
    }

    private void OnTypographyChanged(object? sender, EventArgs e)
    {
        Typography.ApplyTo(_settings);
        AppLog.Debug($"Typography changed: fontSize={Typography.FontSize}, lineHeight={Typography.LineHeight:0.00}, fontFamily={Typography.SelectedFontOption}, readingWidth={Typography.SelectedReadingWidthOption}");
        _ = _bridge.SendTypographyAsync(Typography.ToTypography());
        ScheduleSettingsSave();
    }

    private async Task EnsureServerStartedAsync()
    {
        if (_readerServer.BaseUri is not null)
        {
            return;
        }

        await _readerServer.StartAsync();
        _readerServer.SetTheme(_themeService.GetSnapshot(_themeService.Current));
    }

    private void ShowNotice(string text)
    {
        NoticeText = text;
        IsNoticeVisible = true;
        _noticeCts?.Cancel();
        _noticeCts?.Dispose();
        var cts = new CancellationTokenSource();
        _noticeCts = cts;
        _ = DismissNoticeAfterDelayAsync(cts.Token);
    }

    private async Task DismissNoticeAfterDelayAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(AppBaseData.NoticeDurationMs, cancellationToken);
            if (!cancellationToken.IsCancellationRequested)
            {
                IsNoticeVisible = false;
            }
        }
        catch (OperationCanceledException)
        {
            // Replaced by a new notice or dismissed.
        }
    }

    private void AddDiagnostic(string message)
    {
        _diagnostics.Add($"{DateTimeOffset.Now:HH:mm:ss.fff} {message}");
        if (_diagnostics.Count > 50)
        {
            _diagnostics.RemoveAt(0);
        }
    }

    private string BuildDiagnosticsText()
    {
        var builder = new StringBuilder();
        builder.AppendLine("MarkdownReader diagnostics");
        builder.AppendLine($"Time: {DateTimeOffset.Now:O}");
        builder.AppendLine($"OS: {RuntimeInformation.OSDescription}");
        builder.AppendLine($"Runtime: {RuntimeInformation.FrameworkDescription}");
        builder.AppendLine($"HostState: {ReaderHostState}");
        builder.AppendLine($"LastError: {_lastError}");
        builder.AppendLine($"Root: {_rootPath ?? "(none)"}");
        builder.AppendLine($"Document: {_currentDocumentPath ?? "(none)"}");
        builder.AppendLine($"ClientErrors: {_clientErrorCount}");
        builder.AppendLine("---");
        foreach (var line in _diagnostics)
        {
            builder.AppendLine(line);
        }

        return builder.ToString();
    }
}
