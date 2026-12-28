using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform;
using Avalonia.VisualTree;
using MarkdownReader.App.Common;
using MarkdownReader.App.ViewModels;
using MarkdownReader.Core.Models;

namespace MarkdownReader.App.Views;

public partial class SettingsWindow : Window
{
    private readonly MainWindowViewModel _viewModel;

    public SettingsWindow(MainWindowViewModel viewModel)
    {
        _viewModel = viewModel;
        InitializeComponent();
        Icon = MarkdownReader.App.Common.AppIconHelper.LoadWindowIcon();
        DataContext = viewModel;
        Opened += OnWindowOpened;
    }

    private void OnWindowOpened(object? sender, EventArgs e)
    {
        DwmWindowChrome.ApplyRoundedCornersAndShadow(this, logResult: true);
    }

    private void OnMenuThemeClick(object? sender, RoutedEventArgs e) => ShowPage(0);

    private void OnMenuLayoutClick(object? sender, RoutedEventArgs e) => ShowPage(1);

    private void OnMenuTypographyClick(object? sender, RoutedEventArgs e) => ShowPage(2);

    private void OnMenuContextMenuClick(object? sender, RoutedEventArgs e) => ShowPage(3);

    private void OnMenuAboutClick(object? sender, RoutedEventArgs e) => ShowPage(4);

    private void ShowPage(int page)
    {
        if (page == 3)
        {
            _viewModel.RefreshContextMenuStates();
        }

        ThemePage.IsVisible = page == 0;
        LayoutPage.IsVisible = page == 1;
        TypographyPage.IsVisible = page == 2;
        ContextMenuPage.IsVisible = page == 3;
        AboutPage.IsVisible = page == 4;
        MenuThemeButton.Classes.Set("active", page == 0);
        MenuLayoutButton.Classes.Set("active", page == 1);
        MenuTypographyButton.Classes.Set("active", page == 2);
        MenuContextMenuButton.Classes.Set("active", page == 3);
        MenuAboutButton.Classes.Set("active", page == 4);
        PageTitleText.Text = page switch
        {
            0 => "外观主题",
            1 => "面板布局",
            2 => "字体与排版",
            3 => "右键与关联",
            _ => UiText.AboutTitle,
        };
    }

    private void OnTitleBarPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || IsInsideButton(e.Source as Visual))
        {
            return;
        }

        BeginMoveDrag(e);
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e) => Close();

    private void OnDoneClick(object? sender, RoutedEventArgs e) => Close();

    private void OnOpenDefaultAppsClick(object? sender, RoutedEventArgs e)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ms-settings:defaultapps") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            AppLog.Error("Failed to open Windows default apps settings", ex);
        }
    }

    private void OnThemeClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: ThemeOptionViewModel option })
        {
            _viewModel.SelectTheme(option.Kind);
        }
    }

    private void OnLayoutOptionClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string tag } && Enum.TryParse<PanelLayoutKind>(tag, out var kind))
        {
            _viewModel.SelectPanelLayout(kind);
        }
    }

    private void OnStackOrderClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string tag } && Enum.TryParse<PanelStackOrder>(tag, out var order))
        {
            _viewModel.SelectPanelStackOrder(order);
        }
    }

    private void OnFontDecreaseClick(object? sender, RoutedEventArgs e) => _viewModel.Typography.DecreaseFont();

    private void OnFontIncreaseClick(object? sender, RoutedEventArgs e) => _viewModel.Typography.IncreaseFont();

    private void OnLineHeightDecreaseClick(object? sender, RoutedEventArgs e) => _viewModel.Typography.DecreaseLineHeight();

    private void OnLineHeightIncreaseClick(object? sender, RoutedEventArgs e) => _viewModel.Typography.IncreaseLineHeight();

    private void OnResetTypographyClick(object? sender, RoutedEventArgs e) => _viewModel.Typography.ResetAll();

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
}
