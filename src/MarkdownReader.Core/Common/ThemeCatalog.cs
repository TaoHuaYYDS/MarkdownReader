using MarkdownReader.Core.Models;

namespace MarkdownReader.Core.Common;

public static class ThemeCatalog
{
    private static readonly IReadOnlyDictionary<ThemeKind, ThemePalette> Palettes =
        new Dictionary<ThemeKind, ThemePalette>
        {
            [ThemeKind.Light] = CreateLight(),
            [ThemeKind.Dark] = CreateDark(),
            [ThemeKind.GreenBean] = CreateGreenBean(),
            [ThemeKind.Paper] = CreatePaper(),
        };

    public static IReadOnlyCollection<ThemeKind> AllThemes { get; } =
        new[] { ThemeKind.Light, ThemeKind.Dark, ThemeKind.GreenBean, ThemeKind.Paper };

    public static ThemePalette GetPalette(ThemeKind theme)
    {
        if (!Palettes.TryGetValue(theme, out var palette))
        {
            throw new ArgumentOutOfRangeException(nameof(theme), theme, "Unknown theme.");
        }

        return palette;
    }

    public static ThemeSnapshot GetSnapshot(ThemeKind theme)
    {
        var palette = GetPalette(theme);
        return new ThemeSnapshot(GetThemeName(theme), IsDark(theme), palette.Tokens);
    }

    public static string GetThemeName(ThemeKind theme) => theme switch
    {
        ThemeKind.Light => "light",
        ThemeKind.Dark => "dark",
        ThemeKind.GreenBean => "greenBean",
        ThemeKind.Paper => "paper",
        _ => throw new ArgumentOutOfRangeException(nameof(theme), theme, "Unknown theme."),
    };

    public static bool IsDark(ThemeKind theme) => theme == ThemeKind.Dark;

    private static ThemePalette CreateLight() => new(Tokens(
        ("--mr-bg-app", "#F3F4F6"), ("--mr-bg-sidebar", "#F7F8FA"), ("--mr-bg-reader", "#FFFFFF"),
        ("--mr-bg-elevated", "#FFFFFF"), ("--mr-bg-hover", "#EAEDF1"), ("--mr-bg-active", "#DCE7FB"),
        ("--mr-border", "#E3E6EA"), ("--mr-border-strong", "#CBD1D9"), ("--mr-text", "#1F2328"),
        ("--mr-text-secondary", "#4B5563"), ("--mr-text-muted", "#5B6571"), ("--mr-accent", "#2458C4"),
        ("--mr-accent-hover", "#1D4CAB"), ("--mr-accent-contrast", "#FFFFFF"), ("--mr-selection", "#D7E4FB"),
        ("--mr-link", "#1F5FBF"), ("--mr-code-bg", "#F6F8FA"), ("--mr-code-inline-bg", "#EEF1F4"),
        ("--mr-code-border", "#E3E6EA"), ("--mr-quote-border", "#C9D1DB"), ("--mr-table-header-bg", "#F5F7F9"),
        ("--mr-scrollbar", "#C4CBD4"), ("--mr-danger", "#B42318"), ("--mr-warning", "#946200"),
        ("--mr-success", "#1E7A3C"), ("--mr-info", "#1D5FBF"), ("--mr-danger-bg", "#FDECEA"),
        ("--mr-warning-bg", "#FFF6E0"), ("--mr-success-bg", "#EAF7EE"), ("--mr-info-bg", "#EAF2FD"),
        ("--mr-syn-keyword", "#A626A4"), ("--mr-syn-string", "#2E7D32"), ("--mr-syn-number", "#B45309"),
        ("--mr-syn-comment", "#6A737D"), ("--mr-syn-function", "#1F5FBF"), ("--mr-syn-type", "#7A5200"),
        ("--mr-syn-tag", "#B31D28"), ("--mr-syn-attr", "#9A4A12"), ("--mr-syn-literal", "#0F6B75")));

    private static ThemePalette CreateDark() => new(Tokens(
        ("--mr-bg-app", "#0E1014"), ("--mr-bg-sidebar", "#12151B"), ("--mr-bg-reader", "#15181E"),
        ("--mr-bg-elevated", "#1C2028"), ("--mr-bg-hover", "#232833"), ("--mr-bg-active", "#26324A"),
        ("--mr-border", "#282D37"), ("--mr-border-strong", "#3A4150"), ("--mr-text", "#E8EAED"),
        ("--mr-text-secondary", "#B3BAC5"), ("--mr-text-muted", "#8B94A2"), ("--mr-accent", "#7AA2F7"),
        ("--mr-accent-hover", "#93B4FA"), ("--mr-accent-contrast", "#0E1014"), ("--mr-selection", "#2B3B5C"),
        ("--mr-link", "#8AB4F8"), ("--mr-code-bg", "#1B1F27"), ("--mr-code-inline-bg", "#222733"),
        ("--mr-code-border", "#2D3340"), ("--mr-quote-border", "#3D4555"), ("--mr-table-header-bg", "#1D222C"),
        ("--mr-scrollbar", "#3F4756"), ("--mr-danger", "#F87171"), ("--mr-warning", "#FBBF24"),
        ("--mr-success", "#4ADE80"), ("--mr-info", "#7AA2F7"), ("--mr-danger-bg", "#2A1B1F"),
        ("--mr-warning-bg", "#2B2418"), ("--mr-success-bg", "#18291F"), ("--mr-info-bg", "#1A2436"),
        ("--mr-syn-keyword", "#C678DD"), ("--mr-syn-string", "#98C379"), ("--mr-syn-number", "#D19A66"),
        ("--mr-syn-comment", "#8B949E"), ("--mr-syn-function", "#61AFEF"), ("--mr-syn-type", "#E5C07B"),
        ("--mr-syn-tag", "#E06C75"), ("--mr-syn-attr", "#D19A66"), ("--mr-syn-literal", "#56B6C2")));

    private static ThemePalette CreateGreenBean() => new(Tokens(
        ("--mr-bg-app", "#C9DBC2"), ("--mr-bg-sidebar", "#D2E2CC"), ("--mr-bg-reader", "#DDE9D7"),
        ("--mr-bg-elevated", "#E4EFDF"), ("--mr-bg-hover", "#C3D8BC"), ("--mr-bg-active", "#C1D7B9"),
        ("--mr-border", "#B5C8AE"), ("--mr-border-strong", "#94AE8D"), ("--mr-text", "#223127"),
        ("--mr-text-secondary", "#3B5141"), ("--mr-text-muted", "#435A4A"), ("--mr-accent", "#285F40"),
        ("--mr-accent-hover", "#215236"), ("--mr-accent-contrast", "#FFFFFF"), ("--mr-selection", "#BFD7B7"),
        ("--mr-link", "#2A6042"), ("--mr-code-bg", "#D2E2CC"), ("--mr-code-inline-bg", "#CBDEC5"),
        ("--mr-code-border", "#B5C8AE"), ("--mr-quote-border", "#98B192"), ("--mr-table-header-bg", "#D2E2CC"),
        ("--mr-scrollbar", "#9BB594"), ("--mr-danger", "#9B2C2C"), ("--mr-warning", "#7A5200"),
        ("--mr-success", "#2F6B45"), ("--mr-info", "#2A5E7A"), ("--mr-danger-bg", "#E8D8D0"),
        ("--mr-warning-bg", "#E9E2C8"), ("--mr-success-bg", "#D0E4D4"), ("--mr-info-bg", "#D3E2E0"),
        ("--mr-syn-keyword", "#6B3FA0"), ("--mr-syn-string", "#2F6B33"), ("--mr-syn-number", "#8A4B12"),
        ("--mr-syn-comment", "#4C6352"), ("--mr-syn-function", "#1F5C8A"), ("--mr-syn-type", "#6B4E00"),
        ("--mr-syn-tag", "#9A2F3A"), ("--mr-syn-attr", "#7A4A12"), ("--mr-syn-literal", "#0F6470")));

    private static ThemePalette CreatePaper() => new(Tokens(
        ("--mr-bg-app", "#EDE4D2"), ("--mr-bg-sidebar", "#F2EADA"), ("--mr-bg-reader", "#F8F2E5"),
        ("--mr-bg-elevated", "#FCF8EF"), ("--mr-bg-hover", "#E5DAC5"), ("--mr-bg-active", "#E3D3BA"),
        ("--mr-border", "#D9CCB6"), ("--mr-border-strong", "#C2B093"), ("--mr-text", "#382F26"),
        ("--mr-text-secondary", "#5B4C3D"), ("--mr-text-muted", "#685846"), ("--mr-accent", "#824E1E"),
        ("--mr-accent-hover", "#704219"), ("--mr-accent-contrast", "#FFFFFF"), ("--mr-selection", "#E7D4BC"),
        ("--mr-link", "#854821"), ("--mr-code-bg", "#EFE6D5"), ("--mr-code-inline-bg", "#E9DFCC"),
        ("--mr-code-border", "#D9CCB6"), ("--mr-quote-border", "#C6B496"), ("--mr-table-header-bg", "#EFE6D5"),
        ("--mr-scrollbar", "#C9B89D"), ("--mr-danger", "#9E2F24"), ("--mr-warning", "#7F560F"),
        ("--mr-success", "#3F6B34"), ("--mr-info", "#2F5F7A"), ("--mr-danger-bg", "#F0DED3"),
        ("--mr-warning-bg", "#F1E6C9"), ("--mr-success-bg", "#E3E8D2"), ("--mr-info-bg", "#E0E6DF"),
        ("--mr-syn-keyword", "#7A3E8F"), ("--mr-syn-string", "#3F6B2F"), ("--mr-syn-number", "#9A4A18"),
        ("--mr-syn-comment", "#6B5D4C"), ("--mr-syn-function", "#1F5A8C"), ("--mr-syn-type", "#7A4E00"),
        ("--mr-syn-tag", "#9E2F2F"), ("--mr-syn-attr", "#8A4A12"), ("--mr-syn-literal", "#1F6B70")));

    private static IReadOnlyDictionary<string, string> Tokens(params (string Key, string Value)[] items)
    {
        var tokens = new Dictionary<string, string>(items.Length, StringComparer.Ordinal);
        foreach (var (key, value) in items)
        {
            tokens.Add(key, value);
        }

        return tokens;
    }
}
