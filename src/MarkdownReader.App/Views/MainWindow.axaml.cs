using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Avalonia.Controls.Primitives;
using Avalonia.Platform;
using Avalonia.Interactivity;
using MarkdownReader.App.Common;
using MarkdownReader.App.Controls;
using MarkdownReader.App.ViewModels;

namespace MarkdownReader.App.Views;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;
    private bool _shutdownStarted;
    private bool _shutdownCompleted;
    private bool _allowCloseDespiteDirty;

    public string? StartupPath { get; set; }

    public MainWindow(MainWindowViewModel viewModel)
    {
        _viewModel = viewModel;
        InitializeComponent();
        Icon = MarkdownReader.App.Common.AppIconHelper.LoadWindowIcon();
        DataContext = viewModel;
        InitializeResizeCursors();
        InitializePanelSplitterCursors();
        SubscribePanelLayoutChanges();
        InitializeEditPane();
        Opened += OnWindowOpened;
    }

    private async void OnWindowOpened(object? sender, EventArgs e)
    {
        AppLog.Info("Main window opened");
        MarkdownReader.App.Common.StartupTiming.Mark("Window.Opened");
        InitializeWindowChrome();
        try
        {
            await _viewModel.InitializeAsync(this, ReaderHost);
            MarkdownReader.App.Common.StartupTiming.Mark("ViewModel.InitializeAsync completed");
            if (!string.IsNullOrWhiteSpace(StartupPath))
            {
                await _viewModel.OpenStartupPathAsync(StartupPath);
                MarkdownReader.App.Common.StartupTiming.Mark("OpenStartupPathAsync completed");
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("Main window initialization failed", ex);
            Debug.WriteLine(ex);
        }
    }

    protected override async void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        if (_shutdownCompleted)
        {
            return;
        }

        e.Cancel = true;
        if (_shutdownStarted)
        {
            return;
        }

        if (_viewModel.IsDirty && !_allowCloseDespiteDirty)
        {
            AppLog.Info("Prompting for unsaved changes before closing window");
            if (!await _viewModel.ConfirmBeforeLosingChangesAsync())
            {
                AppLog.Info("Window close canceled by user in save prompt");
                return;
            }

            _allowCloseDespiteDirty = true;
        }

        AppLog.Info("Main window closing");
        _shutdownStarted = true;
        try
        {
            await _viewModel.ShutdownAsync().WaitAsync(TimeSpan.FromSeconds(5));
        }
        catch (Exception ex)
        {
            AppLog.Error("Shutdown timed out or failed", ex);
            Debug.WriteLine(ex);
        }

        ReaderHost.Release();
        _shutdownCompleted = true;
        AppLog.Info("Main window closed");
        Close();
    }

    private async void OnOpenFileClick(object? sender, RoutedEventArgs e)
    {
        await _viewModel.OpenFileAsync(this);
    }

    private async void OnToggleEditClick(object? sender, RoutedEventArgs e)
    {
        await _viewModel.ToggleEditModeAsync();
    }

    private async void OnOpenFolderClick(object? sender, RoutedEventArgs e)
    {
        await _viewModel.OpenFolderAsync(this);
    }

    private void OnRecentClick(object? sender, RoutedEventArgs e)
    {
        if (RecentPopup.Child is RecentMenuView menu)
        {
            menu.Bind(_viewModel);
        }

        RecentPopup.PlacementTarget = RecentButton;
        RecentPopup.IsOpen = true;
    }

    private void OnRecentMenuCloseRequested(object? sender, EventArgs e)
    {
        RecentPopup.IsOpen = false;
    }

    private void OnToggleLeftSidebarClick(object? sender, RoutedEventArgs e)
    {
        _viewModel.ToggleLeftSidebar();
    }

    private void OnToggleRightSidebarClick(object? sender, RoutedEventArgs e)
    {
        _viewModel.ToggleRightSidebar();
    }

    private async void OnStatePrimaryClick(object? sender, RoutedEventArgs e)
    {
        await _viewModel.ExecuteStatePrimaryAsync(this);
    }

    private async void OnCopyDiagnosticsClick(object? sender, RoutedEventArgs e)
    {
        await _viewModel.CopyDiagnosticsAsync();
    }

    private void OnDismissNoticeClick(object? sender, RoutedEventArgs e)
    {
        _viewModel.DismissNotice();
    }

    private void OnTitleBarPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || IsInsideButton(e.Source as Visual))
        {
            return;
        }

        if (e.ClickCount == 2)
        {
            ToggleMaximize();
            return;
        }

        BeginMoveDrag(e);
    }

    private async void OnRefreshExplorerClick(object? sender, RoutedEventArgs e)
    {
        await _viewModel.RefreshExplorerAsync();
    }

    private async void OnRefreshDocumentClick(object? sender, RoutedEventArgs e)
    {
        await _viewModel.RefreshCurrentDocumentAsync();
    }

    private async void OnRevealInFolderClick(object? sender, RoutedEventArgs e)
    {
        await _viewModel.OpenCurrentDocumentFolderAsync();
    }

    private void OnMinimizeClick(object? sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void OnMaximizeClick(object? sender, RoutedEventArgs e)
    {
        ToggleMaximize();
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }

    private void ToggleMaximize()
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private static bool IsInsideButton(Visual? source)
    {
        var current = source;
        while (current is not null)
        {
            if (current is Button)
            {
                return true;
            }

            current = current.GetVisualParent();
        }

        return false;
    }

    private async void OnExplorerItemClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: FileTreeNodeViewModel node })
        {
            await _viewModel.ActivateExplorerItemAsync(node);
        }
    }

    private async void OnOutlineItemClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: OutlineItemViewModel item })
        {
            await _viewModel.ScrollToOutlineHeadingAsync(item.Id);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape && RecentPopup.IsOpen)
        {
            RecentPopup.IsOpen = false;
            e.Handled = true;
            return;
        }

        if (_viewModel.IsEditMode && e.Key == Key.S
            && ((e.KeyModifiers & KeyModifiers.Control) != 0 || (e.KeyModifiers & KeyModifiers.Meta) != 0))
        {
            e.Handled = true;
            _ = _viewModel.SaveCurrentDocumentAsync();
            return;
        }

        base.OnKeyDown(e);
    }
}
