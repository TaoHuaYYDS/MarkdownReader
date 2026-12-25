using MarkdownReader.Core.Models;

namespace MarkdownReader.App.Interfaces;

public interface IThemeService
{
    ThemeKind Current { get; }
    event EventHandler? ThemeChanged;
    void Apply(ThemeKind theme);
    ThemeSnapshot GetSnapshot(ThemeKind theme);
}
