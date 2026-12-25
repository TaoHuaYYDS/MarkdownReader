using Avalonia.Media;
using MarkdownReader.App.Common;
using MarkdownReader.Core.Common;
using MarkdownReader.Core.Models;

namespace MarkdownReader.App.ViewModels;

public sealed partial class MainWindowViewModel
{
    private void InitializeThemeOptions()
    {
        Themes.Clear();
        foreach (var kind in ThemeCatalog.AllThemes)
        {
            var tokens = ThemeCatalog.GetPalette(kind).Tokens;
            var swatch = new SolidColorBrush(Color.Parse(tokens["--mr-bg-reader"]));
            var accent = new SolidColorBrush(Color.Parse(tokens["--mr-accent"]));
            var app = new SolidColorBrush(Color.Parse(tokens["--mr-bg-app"]));
            var sidebar = new SolidColorBrush(Color.Parse(tokens["--mr-bg-sidebar"]));
            Themes.Add(new ThemeOptionViewModel(kind, GetThemeDisplayName(kind), swatch, accent, app, sidebar)
            {
                IsSelected = kind == _themeService.Current,
            });
        }
    }

    private void UpdateThemeSelection()
    {
        foreach (var option in Themes)
        {
            option.IsSelected = option.Kind == _themeService.Current;
        }
    }

    private static string GetThemeDisplayName(ThemeKind kind) => kind switch
    {
        ThemeKind.Dark => UiText.ThemeDark,
        ThemeKind.GreenBean => UiText.ThemeGreenBean,
        ThemeKind.Paper => UiText.ThemePaper,
        _ => UiText.ThemeLight,
    };

    private void ApplyThemeCore(ThemeKind theme, bool persist)
    {
        _settings.Theme = theme;
        _themeService.Apply(theme);
        var snapshot = _themeService.GetSnapshot(_themeService.Current);
        _readerServer.SetTheme(snapshot);
        _ = _bridge.SendThemeAsync(snapshot);
        UpdateThemeSelection();
        OnPropertyChanged(nameof(CurrentTheme));
        AppLog.Info($"Theme applied: {theme}");
        if (persist)
        {
            ScheduleSettingsSave();
        }
    }
}
