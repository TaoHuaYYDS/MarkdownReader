namespace MarkdownReader.Core.Models;

public sealed class AppSettings
{
    public int SchemaVersion { get; set; } = 1;
    public ThemeKind Theme { get; set; } = ThemeKind.Light;
    public double FontSize { get; set; } = 16;
    public string? FontFamily { get; set; }
    public double LineHeight { get; set; } = 1.75;
    public ReadingWidthMode ReadingWidth { get; set; } = ReadingWidthMode.Fluid;
    public bool IsExplorerVisible { get; set; } = true;
    public bool IsOutlineVisible { get; set; } = true;
    public double ExplorerWidth { get; set; } = 260;
    public double OutlineWidth { get; set; } = 240;
    public PanelLayoutKind PanelLayout { get; set; } = PanelLayoutKind.LeftExplorerRightOutline;
    public PanelStackOrder PanelStackOrder { get; set; } = PanelStackOrder.ExplorerTop;
    public double StackedColumnWidth { get; set; } = 260;
    public string? LastFolderPath { get; set; }
    public List<string> RecentFiles { get; set; } = new();
    public List<string> RecentFolders { get; set; } = new();

    public static AppSettings CreateDefault() => new();
}
