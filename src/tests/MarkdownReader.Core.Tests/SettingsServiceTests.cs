using System.Text.Json;
using MarkdownReader.Core.Common;
using MarkdownReader.Core.Models;
using MarkdownReader.Core.Services;
using Xunit;

namespace MarkdownReader.Core.Tests;

public sealed class SettingsServiceTests : TestTempDirectory
{
    private readonly SettingsService _service;

    public SettingsServiceTests()
    {
        var provider = new FakeRuntimePathProvider(Path.Combine(BasePath, "settings-data"));
        _service = new SettingsService(provider);
    }

    [Fact]
    public async Task LoadAsync_NoFile_ReturnsDefaultsWithoutCreatingFile()
    {
        var result = await _service.LoadAsync();
        Assert.True(result.UsedDefaults);
        Assert.Null(result.Warning);
        Assert.Equal(ThemeKind.Light, result.Settings.Theme);
        Assert.Equal(PanelLayoutKind.LeftExplorerRightOutline, result.Settings.PanelLayout);
        Assert.Equal(PanelStackOrder.ExplorerTop, result.Settings.PanelStackOrder);
        Assert.Equal(260, result.Settings.StackedColumnWidth);
        Assert.Empty(result.Settings.RecentFiles);
        Assert.Empty(result.Settings.RecentFolders);
        Assert.False(File.Exists(Path.Combine(BasePath, "settings-data", "settings.json")));
    }

    [Fact]
    public async Task SaveAndLoad_RoundTripsRecentHistory()
    {
        var files = new List<string> { Path.Combine(BasePath, "a.md"), Path.Combine(BasePath, "b.md") };
        var folders = new List<string> { Path.Combine(BasePath, "notes") };
        var settings = AppSettings.CreateDefault();
        settings.RecentFiles = files;
        settings.RecentFolders = folders;

        await _service.SaveAsync(settings);
        var loaded = await _service.LoadAsync();
        Assert.False(loaded.UsedDefaults);
        Assert.Equal(files, loaded.Settings.RecentFiles);
        Assert.Equal(folders, loaded.Settings.RecentFolders);
    }

    [Fact]
    public async Task LoadAsync_NormalizesRecentHistory()
    {
        var fileA = Path.Combine(BasePath, "notes", "a.md");
        var fileItems = new List<object> { $"  {fileA}  ", fileA };
        for (var i = 0; i < 12; i++)
        {
            fileItems.Add(Path.Combine(BasePath, $"doc{i}.md"));
        }

        var folderA = Path.Combine(BasePath, "notes");
        var folderWork = Path.Combine(BasePath, "work");
        var raw = JsonSerializer.Serialize(new
        {
            schemaVersion = 1,
            recentFiles = fileItems,
            recentFolders = new object[] { folderA + Path.DirectorySeparatorChar, folderA, "   ", 123, folderWork },
        });
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        await File.WriteAllTextAsync(SettingsPath, raw);

        var result = await _service.LoadAsync();
        Assert.False(result.UsedDefaults);
        Assert.Equal(BaseData.MaxRecentFiles, result.Settings.RecentFiles.Count);
        Assert.Equal(fileA, result.Settings.RecentFiles[0]);
        Assert.Equal(Path.Combine(BasePath, "doc8.md"), result.Settings.RecentFiles[9]);
        Assert.Equal(new[] { folderA, folderWork }, result.Settings.RecentFolders);
    }

    [Fact]
    public async Task SaveAndLoad_RoundTripsLayoutAndTypographySettings()
    {
        var settings = AppSettings.CreateDefault();
        settings.Theme = ThemeKind.Paper;
        settings.PanelLayout = PanelLayoutKind.RightStacked;
        settings.PanelStackOrder = PanelStackOrder.OutlineTop;
        settings.StackedColumnWidth = 318;
        settings.ExplorerWidth = 300;
        settings.IsExplorerVisible = false;

        await _service.SaveAsync(settings);
        var loaded = await _service.LoadAsync();
        Assert.False(loaded.UsedDefaults);
        Assert.Equal(ThemeKind.Paper, loaded.Settings.Theme);
        Assert.Equal(PanelLayoutKind.RightStacked, loaded.Settings.PanelLayout);
        Assert.Equal(PanelStackOrder.OutlineTop, loaded.Settings.PanelStackOrder);
        Assert.Equal(318, loaded.Settings.StackedColumnWidth);
        Assert.Equal(300, loaded.Settings.ExplorerWidth);
        Assert.False(loaded.Settings.IsExplorerVisible);
    }

    [Fact]
    public async Task SaveAsync_WritesCamelCaseEnumStrings()
    {
        var settings = AppSettings.CreateDefault();
        settings.PanelLayout = PanelLayoutKind.LeftStacked;
        settings.PanelStackOrder = PanelStackOrder.OutlineTop;
        await _service.SaveAsync(settings);

        using var json = JsonDocument.Parse(await File.ReadAllTextAsync(SettingsPath));
        Assert.Equal("leftStacked", json.RootElement.GetProperty("panelLayout").GetString());
        Assert.Equal("outlineTop", json.RootElement.GetProperty("panelStackOrder").GetString());
    }

    [Fact]
    public async Task LoadAsync_CorruptedJson_BacksUpAndReturnsDefaultsWithWarning()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        await File.WriteAllTextAsync(SettingsPath, "{ not valid json ");
        var result = await _service.LoadAsync();
        Assert.True(result.UsedDefaults);
        Assert.NotNull(result.Warning);
        Assert.True(result.Settings.PanelLayout == PanelLayoutKind.LeftExplorerRightOutline);
        var backups = Directory.GetFiles(Path.GetDirectoryName(SettingsPath)!, "settings.json.corrupt-*");
        Assert.Single(backups);
    }

    [Theory]
    [InlineData("bogus", "bogus", 999, PanelLayoutKind.LeftExplorerRightOutline, PanelStackOrder.ExplorerTop, 420)]
    [InlineData("leftStacked", "outlineTop", 100, PanelLayoutKind.LeftStacked, PanelStackOrder.OutlineTop, 200)]
    public async Task LoadAsync_InvalidLayoutStringsAndOutOfRangeWidth_AreNormalized(
        string layout, string order, double stackedWidth,
        PanelLayoutKind expectedLayout, PanelStackOrder expectedOrder, double expectedWidth)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        var json = $"{{\"schemaVersion\":1,\"panelLayout\":\"{layout}\",\"panelStackOrder\":\"{order}\",\"stackedColumnWidth\":{stackedWidth}}}";
        await File.WriteAllTextAsync(SettingsPath, json);
        var result = await _service.LoadAsync();
        Assert.False(result.UsedDefaults);
        Assert.Equal(expectedLayout, result.Settings.PanelLayout);
        Assert.Equal(expectedOrder, result.Settings.PanelStackOrder);
        Assert.Equal(expectedWidth, result.Settings.StackedColumnWidth);
    }

    [Fact]
    public async Task LoadAsync_NewerSchemaVersion_DoesNotOverwriteExistingFile()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        const string raw = "{\"schemaVersion\":99,\"theme\":\"dark\"}";
        await File.WriteAllTextAsync(SettingsPath, raw);
        var result = await _service.LoadAsync();
        Assert.True(result.UsedDefaults);
        Assert.NotNull(result.Warning);
        Assert.Equal(raw, await File.ReadAllTextAsync(SettingsPath));
    }

    private string SettingsPath => Path.Combine(BasePath, "settings-data", BaseData.SettingsFileName);
}
