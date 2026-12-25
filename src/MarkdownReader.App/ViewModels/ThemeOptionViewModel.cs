using Avalonia.Media;
using MarkdownReader.Core.Models;

namespace MarkdownReader.App.ViewModels;

public sealed class ThemeOptionViewModel : ViewModelBase
{
    private bool _isSelected;

    public ThemeOptionViewModel(ThemeKind kind, string displayName, IBrush swatchBrush, IBrush accentBrush, IBrush? appBrush = null, IBrush? sidebarBrush = null)
    {
        Kind = kind;
        DisplayName = displayName;
        SwatchBrush = swatchBrush;
        AccentBrush = accentBrush;
        AppBrush = appBrush ?? swatchBrush;
        SidebarBrush = sidebarBrush ?? swatchBrush;
    }

    public ThemeKind Kind { get; }

    public string DisplayName { get; }

    public IBrush SwatchBrush { get; }

    public IBrush AccentBrush { get; }

    public IBrush AppBrush { get; }

    public IBrush SidebarBrush { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}
