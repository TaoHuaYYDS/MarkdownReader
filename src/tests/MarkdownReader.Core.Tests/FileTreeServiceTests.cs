using MarkdownReader.Core.Services;
using Xunit;

namespace MarkdownReader.Core.Tests;

public sealed class FileTreeServiceTests : TestTempDirectory
{
    private readonly FileTreeService _service = new();

    [Fact]
    public async Task GetChildrenAsync_ShowsOnlyMarkdownExtensionsAndDirectories()
    {
        TouchFile("a.md");
        TouchFile("b.markdown");
        TouchFile("c.mdown");
        TouchFile("d.txt", "plain text");
        TouchFile("e.pdf", "pdf");
        TouchFile("f.exe", "exe");
        TouchFile("noext", "none");
        TouchFile("folder/inner.md", "inner");

        var result = await _service.GetChildrenAsync(RootPath);
        Assert.Null(result.ErrorMessage);
        var names = result.Items.Select(n => n.Name).ToList();
        Assert.Contains("a.md", names);
        Assert.Contains("b.markdown", names);
        Assert.Contains("c.mdown", names);
        Assert.Contains("folder", names);
        Assert.DoesNotContain("d.txt", names);
        Assert.DoesNotContain("e.pdf", names);
        Assert.DoesNotContain("f.exe", names);
        Assert.DoesNotContain("noext", names);
    }

    [Fact]
    public async Task GetChildrenAsync_SkipsDotPrefixedAndIgnoredDirectories()
    {
        TouchFile(".hidden.md");
        TouchFile(".git/config", "x");
        TouchFile("node_modules/pkg/readme.md", "x");
        TouchFile("bin/a.md", "x");
        TouchFile("visible.md");

        var result = await _service.GetChildrenAsync(RootPath);
        Assert.Null(result.ErrorMessage);
        Assert.Single(result.Items);
        Assert.Equal("visible.md", result.Items[0].Name);
    }

    [Fact]
    public async Task GetChildrenAsync_DirectoriesFirstAndNaturalSort()
    {
        TouchFile("a10.md");
        TouchFile("a2.md");
        TouchFile("a1.md");
        TouchFile("sub/inner.md");

        var result = await _service.GetChildrenAsync(RootPath);
        var names = result.Items.Select(n => n.Name).ToList();
        Assert.Equal("sub", names[0]);
        Assert.True(names.IndexOf("a1.md") < names.IndexOf("a2.md"));
        Assert.True(names.IndexOf("a2.md") < names.IndexOf("a10.md"));
    }

    [Fact]
    public async Task GetChildrenAsync_EmptyFolder_ReturnsEmptyItemsWithoutError()
    {
        var result = await _service.GetChildrenAsync(RootPath);
        Assert.Empty(result.Items);
        Assert.Null(result.ErrorMessage);
    }

    [Fact]
    public async Task GetChildrenAsync_NonExistentDirectory_Throws()
    {
        await Assert.ThrowsAsync<DirectoryNotFoundException>(() => _service.GetChildrenAsync(Path.Combine(RootPath, "no-such-dir")));
    }

    [Fact]
    public async Task GetChildrenAsync_BlankDirectory_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _service.GetChildrenAsync(""));
    }
}
