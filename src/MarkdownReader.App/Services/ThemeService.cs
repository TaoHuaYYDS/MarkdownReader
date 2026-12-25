using System.Text;
using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using MarkdownReader.App.Interfaces;
using MarkdownReader.Core.Common;
using MarkdownReader.Core.Models;

namespace MarkdownReader.App.Services;

public sealed class ThemeService : IThemeService
{
    public ThemeKind Current { get; private set; } = ThemeKind.Light;

    public event EventHandler? ThemeChanged;

    public void Apply(ThemeKind theme)
    {
        if (!Enum.IsDefined(theme))
        {
            theme = ThemeKind.Light;
        }

        var snapshot = ThemeCatalog.GetSnapshot(theme);
        var resources = Application.Current?.Resources;
        if (resources is not null)
        {
            foreach (var (key, value) in snapshot.Tokens)
            {
                resources[ToResourceKey(key)] = new SolidColorBrush(Color.Parse(value));
            }
        }

        if (Application.Current is not null)
        {
            Application.Current.RequestedThemeVariant = snapshot.IsDark ? ThemeVariant.Dark : ThemeVariant.Light;
        }

        Current = theme;
        ThemeChanged?.Invoke(this, EventArgs.Empty);
    }

    public ThemeSnapshot GetSnapshot(ThemeKind theme)
    {
        return ThemeCatalog.GetSnapshot(theme);
    }

    private static string ToResourceKey(string cssVariable)
    {
        var name = cssVariable.StartsWith("--mr-", StringComparison.Ordinal)
            ? cssVariable[5..]
            : cssVariable.TrimStart('-');
        var builder = new StringBuilder("Mr", 32);
        foreach (var part in name.Split('-', StringSplitOptions.RemoveEmptyEntries))
        {
            builder.Append(char.ToUpperInvariant(part[0]));
            builder.Append(part.AsSpan(1));
        }

        return builder.ToString();
    }
}
