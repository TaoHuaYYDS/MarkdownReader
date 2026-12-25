using Avalonia.Media;
using MarkdownReader.App.Common;
using MarkdownReader.App.Interfaces;

namespace MarkdownReader.App.Services;

public sealed class FontCatalogService : IFontCatalogService
{
    private IReadOnlyList<string>? _cached;

    public IReadOnlyList<string> GetInstalledFontFamilies()
    {
        if (_cached is not null)
        {
            return _cached;
        }

        try
        {
            _cached = FontManager.Current.SystemFonts
                .Select(family => family.Name)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase)
                .ToArray();
        }
        catch (Exception ex)
        {
            AppLog.Error("Failed to enumerate installed fonts", ex);
            _cached = Array.Empty<string>();
        }

        return _cached;
    }
}
