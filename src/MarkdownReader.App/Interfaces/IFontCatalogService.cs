namespace MarkdownReader.App.Interfaces;

public interface IFontCatalogService
{
    IReadOnlyList<string> GetInstalledFontFamilies();
}
