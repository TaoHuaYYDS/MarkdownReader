using MarkdownReader.Core.Common;
using MarkdownReader.Core.Models;
using MarkdownReader.Core.Services;
using Xunit;

namespace MarkdownReader.Core.Tests;

public sealed class PathResolverTests : TestTempDirectory
{
    private readonly PathResolver _resolver = new();
    private readonly string _documentPath;

    public PathResolverTests()
    {
        _documentPath = TouchFile("current.md", "# doc");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("//example.com/a.md")]
    public void ResolveLink_InvalidOrProtocolRelativeHref_ReturnsBlocked(string href)
    {
        Assert.Equal(LinkKind.Blocked, _resolver.ResolveLink(RootPath, _documentPath, href).Kind);
    }

    [Fact]
    public void ResolveLink_OverlongHref_ReturnsBlocked()
    {
        var longHref = new string('a', BaseData.MaxHrefLength + 1);
        Assert.Equal(LinkKind.Blocked, _resolver.ResolveLink(RootPath, _documentPath, longHref).Kind);
    }

    [Fact]
    public void ResolveLink_RootOrDocumentBlank_ReturnsBlocked()
    {
        Assert.Equal(LinkKind.Blocked, _resolver.ResolveLink("", _documentPath, "a.md").Kind);
        Assert.Equal(LinkKind.Blocked, _resolver.ResolveLink(RootPath, "", "a.md").Kind);
    }

    [Fact]
    public void ResolveLink_Anchor_DecodesFragment()
    {
        var result = _resolver.ResolveLink(RootPath, _documentPath, "#%E6%95%B0%E5%AD%A6");
        Assert.Equal(LinkKind.Anchor, result.Kind);
        Assert.Equal("数学", result.Fragment);
    }

    [Theory]
    [InlineData("https://example.com/page", LinkKind.External)]
    [InlineData("http://example.com", LinkKind.External)]
    [InlineData("mailto:user@example.com", LinkKind.External)]
    [InlineData("javascript:alert(1)", LinkKind.Blocked)]
    [InlineData("file:///C:/temp/a.txt", LinkKind.Blocked)]
    [InlineData("ftp://example.com/a.md", LinkKind.Blocked)]
    public void ResolveLink_SchemeHandling_FollowsWhitelist(string href, LinkKind expected)
    {
        Assert.Equal(expected, _resolver.ResolveLink(RootPath, _documentPath, href).Kind);
    }

    [Theory]
    [InlineData("sub/inner.md")]
    [InlineData("sub/doc.markdown")]
    [InlineData("sub/doc.mdown")]
    [InlineData("sub/note.txt")]
    public void ResolveLink_RelativeMarkdownInsideRoot_OpensInReaderWithFragment(string relative)
    {
        var target = TouchFile(relative, "# inner");
        var result = _resolver.ResolveLink(RootPath, _documentPath, relative + "#%E5%B0%8F%E8%8A%82");
        Assert.Equal(LinkKind.Markdown, result.Kind);
        Assert.Equal(Path.GetFullPath(target), result.Target);
        Assert.Equal("小节", result.Fragment);
    }

    [Fact]
    public void ResolveLink_ExistingFileOutsideRoot_IsBlocked()
    {
        var outside = TouchFile("outside-note.md", "# outside", BasePath);
        Assert.True(File.Exists(outside));
        Assert.Equal(LinkKind.Blocked, _resolver.ResolveLink(RootPath, _documentPath, "../outside-note.md").Kind);
    }

    [Theory]
    [InlineData(".hidden/secret.md")]
    [InlineData("node_modules/pkg/readme.md")]
    [InlineData(".dotfile.md")]
    public void ResolveLink_HiddenOrIgnoredSegments_AreBlocked(string relative)
    {
        TouchFile(relative, "# hidden");
        Assert.Equal(LinkKind.Blocked, _resolver.ResolveLink(RootPath, _documentPath, relative).Kind);
    }

    [Theory]
    [InlineData("img/a.png", LinkKind.LocalFile)]
    [InlineData("doc/a.pdf", LinkKind.LocalFile)]
    [InlineData("bin/a.exe", LinkKind.Blocked)]
    [InlineData("script/a.html", LinkKind.Blocked)]
    public void ResolveLink_ExtensionWhitelist_AppliesForLocalLinks(string relative, LinkKind expected)
    {
        TouchFile(relative, "x");
        Assert.Equal(expected, _resolver.ResolveLink(RootPath, _documentPath, relative).Kind);
    }

    [Fact]
    public void ResolveLink_MissingLocalFile_IsBlocked()
    {
        Assert.Equal(LinkKind.Blocked, _resolver.ResolveLink(RootPath, _documentPath, "missing.md").Kind);
    }

    [Fact]
    public void ResolveLink_AbsoluteWindowsPath_IsBlocked()
    {
        var inside = TouchFile("abs.md", "# abs");
        Assert.Equal(LinkKind.Blocked, _resolver.ResolveLink(RootPath, _documentPath, inside).Kind);
    }

    [Fact]
    public void ResolveAsset_ExistingImageInsideRoot_IsAllowed()
    {
        var image = TouchFile("images/pic.png", "png");
        var result = _resolver.ResolveAsset(RootPath, _documentPath, "images/pic.png");
        Assert.True(result.IsAllowed);
        Assert.Equal(Path.GetFullPath(image), result.FullPath);
    }

    [Theory]
    [InlineData("../outside-note.md")]
    [InlineData("doc/notes.md")]
    [InlineData("doc/run.exe")]
    [InlineData("https://example.com/pic.png")]
    public void ResolveAsset_DisallowedTarget_IsDenied(string href)
    {
        TouchFile("doc/notes.md", "x");
        TouchFile("doc/run.exe", "x");
        var result = _resolver.ResolveAsset(RootPath, _documentPath, href);
        Assert.False(result.IsAllowed);
        Assert.NotNull(result.Error);
    }
}
