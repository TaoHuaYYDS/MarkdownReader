using MarkdownReader.Core.Common;
using MarkdownReader.Core.Models;
using Xunit;

namespace MarkdownReader.Core.Tests;

public sealed class ThemeCatalogTests
{
    private const int ExpectedTokenCount = 39;

    private static readonly (string Fg, string Bg)[] ContrastPairs = BuildContrastPairs();

    [Fact]
    public void AllThemes_HaveIdentical39TokenKeys()
    {
        var expectedKeys = new HashSet<string>(ThemeCatalog.GetPalette(ThemeKind.Light).Tokens.Keys);
        Assert.Equal(ExpectedTokenCount, expectedKeys.Count);

        foreach (var kind in ThemeCatalog.AllThemes)
        {
            var palette = ThemeCatalog.GetPalette(kind);
            Assert.Equal(expectedKeys, new HashSet<string>(palette.Tokens.Keys));
        }
    }

    [Theory]
    [InlineData(ThemeKind.Light)]
    [InlineData(ThemeKind.Dark)]
    [InlineData(ThemeKind.GreenBean)]
    [InlineData(ThemeKind.Paper)]
    public void Palette_AllTokensAreSixDigitHex(ThemeKind kind)
    {
        foreach (var (key, value) in ThemeCatalog.GetPalette(kind).Tokens)
        {
            Assert.True(System.Text.RegularExpressions.Regex.IsMatch(value, "^#[0-9A-Fa-f]{6}$"), $"{key}={value} invalid hex");
        }
    }

    [Theory]
    [InlineData(ThemeKind.Light)]
    [InlineData(ThemeKind.Dark)]
    [InlineData(ThemeKind.GreenBean)]
    [InlineData(ThemeKind.Paper)]
    public void Palette_ContrastPairsMeetWcagAa45(ThemeKind kind)
    {
        var tokens = ThemeCatalog.GetPalette(kind).Tokens;
        foreach (var (fg, bg) in ContrastPairs)
        {
            var ratio = ContrastRatio(tokens[fg], tokens[bg]);
            Assert.True(ratio >= 4.5, $"{kind}: {fg} on {bg} contrast ratio {ratio:F2} < 4.5");
        }
    }

    private static (string Fg, string Bg)[] BuildContrastPairs()
    {
        var pairs = new List<(string, string)>();
        foreach (var fg in new[] { "--mr-text", "--mr-text-secondary", "--mr-text-muted" })
        {
            foreach (var bg in new[] { "--mr-bg-reader", "--mr-bg-app", "--mr-bg-sidebar" })
            {
                pairs.Add((fg, bg));
            }
        }

        pairs.Add(("--mr-text-muted", "--mr-bg-hover"));
        pairs.Add(("--mr-link", "--mr-bg-reader"));
        pairs.Add(("--mr-accent", "--mr-bg-active"));
        pairs.Add(("--mr-accent-contrast", "--mr-accent"));
        pairs.Add(("--mr-accent-contrast", "--mr-accent-hover"));
        foreach (var sem in new[] { "--mr-info", "--mr-success", "--mr-warning", "--mr-danger" })
        {
            pairs.Add((sem, "--mr-bg-reader"));
            pairs.Add((sem, sem + "-bg"));
        }

        foreach (var syn in new[] { "--mr-syn-attr", "--mr-syn-comment", "--mr-syn-function", "--mr-syn-keyword", "--mr-syn-literal", "--mr-syn-number", "--mr-syn-string", "--mr-syn-tag", "--mr-syn-type" })
        {
            pairs.Add((syn, "--mr-code-bg"));
        }

        return pairs.ToArray();
    }

    private static double ContrastRatio(string hexA, string hexB)
    {
        var l1 = RelativeLuminance(hexA);
        var l2 = RelativeLuminance(hexB);
        var lighter = Math.Max(l1, l2);
        var darker = Math.Min(l1, l2);
        return (lighter + 0.05) / (darker + 0.05);
    }

    private static double RelativeLuminance(string hex)
    {
        var span = hex.TrimStart('#').AsSpan();
        var r = Convert.ToInt32(span.Slice(0, 2).ToString(), 16) / 255.0;
        var g = Convert.ToInt32(span.Slice(2, 2).ToString(), 16) / 255.0;
        var b = Convert.ToInt32(span.Slice(4, 2).ToString(), 16) / 255.0;
        static double Lin(double c) => c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        return 0.2126 * Lin(r) + 0.7152 * Lin(g) + 0.0722 * Lin(b);
    }
}
