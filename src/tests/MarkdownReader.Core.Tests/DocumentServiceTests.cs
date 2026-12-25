using System.Text;
using MarkdownReader.Core.Services;
using Xunit;

namespace MarkdownReader.Core.Tests;

public sealed class DocumentServiceTests : TestTempDirectory
{
    private readonly DocumentService _service = new();

    public DocumentServiceTests()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    [Fact]
    public async Task LoadAsync_EmptyFile_ReturnsUtf8EmptyString()
    {
        var path = WriteBytes("empty.md", Array.Empty<byte>());
        var doc = await _service.LoadAsync(path);
        Assert.Equal(string.Empty, doc.Text);
        Assert.Equal("utf-8", doc.EncodingName);
        Assert.Equal(0, doc.ByteLength);
    }

    [Fact]
    public async Task LoadAsync_Utf8WithoutBom_DecodesCorrectly()
    {
        const string text = "# 标题\n正文内容 abc 123";
        var path = WriteBytes("utf8.md", new UTF8Encoding(false).GetBytes(text));
        var doc = await _service.LoadAsync(path);
        Assert.Equal(text, doc.Text);
        Assert.Equal("utf-8", doc.EncodingName);
        Assert.Equal(Path.GetFileName(path), doc.FileName);
    }

    [Fact]
    public async Task LoadAsync_Utf8WithBom_StripsBom()
    {
        const string text = "中文 BOM 测试";
        var bytes = new byte[] { 0xEF, 0xBB, 0xBF }.Concat(new UTF8Encoding(false).GetBytes(text)).ToArray();
        var path = WriteBytes("bom.md", bytes);
        var doc = await _service.LoadAsync(path);
        Assert.Equal(text, doc.Text);
        Assert.Equal("utf-8-bom", doc.EncodingName);
        Assert.False(doc.Text.StartsWith('\uFEFF'));
    }

    [Theory]
    [InlineData("utf-16-le", new byte[] { 0xFF, 0xFE }, "utf-16-le")]
    [InlineData("utf-16-be", new byte[] { 0xFE, 0xFF }, "utf-16-be")]
    public async Task LoadAsync_Utf16WithBom_DecodesCorrectly(string label, byte[] bom, string expectedName)
    {
        var encoding = label == "utf-16-le" ? Encoding.Unicode : Encoding.BigEndianUnicode;
        var bytes = bom.Concat(encoding.GetBytes("UTF16 中文测试")).ToArray();
        var path = WriteBytes(label + ".md", bytes);
        var doc = await _service.LoadAsync(path);
        Assert.Equal("UTF16 中文测试", doc.Text);
        Assert.Equal(expectedName, doc.EncodingName);
    }

    [Fact]
    public async Task LoadAsync_Utf32LeWithBom_DecodesCorrectly()
    {
        var bom = new byte[] { 0xFF, 0xFE, 0x00, 0x00 };
        var body = new UTF32Encoding(false, true).GetBytes("UTF32 测试");
        var path = WriteBytes("utf32.md", bom.Concat(body).ToArray());
        var doc = await _service.LoadAsync(path);
        Assert.Equal("UTF32 测试", doc.Text);
        Assert.Equal("utf-32-le", doc.EncodingName);
    }

    [Fact]
    public async Task LoadAsync_Gb18030Chinese_DecodesAsGb18030()
    {
        // Lead byte 0xB2 is an invalid UTF-8 start byte, guaranteeing GB18030 fallback is exercised.
        var gb = Encoding.GetEncoding("GB18030");
        var bytes = gb.GetBytes("测试文档中文内容");
        var path = WriteBytes("gb18030.md", bytes);
        var doc = await _service.LoadAsync(path);
        Assert.Equal("测试文档中文内容", doc.Text);
        Assert.Equal("gb18030", doc.EncodingName);
    }

    [Fact]
    public async Task LoadAsync_InvalidUtf8AndInvalidGb18030_FallsBackToReplacement()
    {
        // 0x81 lead with 0xFF trail is invalid in GBK/GB18030 and invalid UTF-8.
        var bytes = new byte[] { 0x23, 0x20, 0x81, 0xFF, 0xFE, 0xFE, 0x0A };
        var path = WriteBytes("broken.bin.md", bytes);
        var doc = await _service.LoadAsync(path);
        Assert.Equal("utf-8-replacement", doc.EncodingName);
        Assert.Contains('\uFFFD', doc.Text);
    }

    [Fact]
    public async Task LoadAsync_MissingFile_ThrowsFileNotFound()
    {
        await Assert.ThrowsAsync<FileNotFoundException>(() => _service.LoadAsync(Path.Combine(RootPath, "missing.md")));
    }

    [Fact]
    public async Task LoadAsync_BlankPath_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _service.LoadAsync(" "));
    }

    [Fact]
    public async Task SaveAsync_Utf8Bom_PreservesBomAndContent()
    {
        var path = WriteBytes("save-bom.md", new byte[] { 0xEF, 0xBB, 0xBF }.Concat(new UTF8Encoding(false).GetBytes("旧内容")).ToArray());
        await _service.SaveAsync(path, "新内容 **加粗**", "utf-8-bom");
        var bytes = await File.ReadAllBytesAsync(path);
        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes[..3]);
        var doc = await _service.LoadAsync(path);
        Assert.Equal("新内容 **加粗**", doc.Text);
        Assert.Equal("utf-8-bom", doc.EncodingName);
    }

    [Fact]
    public async Task SaveAsync_Gb18030_PreservesEncoding()
    {
        var gb = Encoding.GetEncoding("GB18030");
        var path = WriteBytes("save-gb.md", gb.GetBytes("原始中文"));
        await _service.SaveAsync(path, "测试文档中文内容", "gb18030");
        var bytes = await File.ReadAllBytesAsync(path);
        Assert.Equal(gb.GetBytes("测试文档中文内容"), bytes);
        var doc = await _service.LoadAsync(path);
        Assert.Equal("gb18030", doc.EncodingName);
    }

    [Fact]
    public async Task SaveAsync_Utf8Plain_WritesNoBomAndLeavesNoTempFiles()
    {
        var path = WriteBytes("save-plain.md", new byte[] { 0xEF, 0xBB, 0xBF, 0x41 });
        await _service.SaveAsync(path, "plain text", "utf-8");
        var bytes = await File.ReadAllBytesAsync(path);
        Assert.Equal(new UTF8Encoding(false).GetBytes("plain text"), bytes);
        Assert.Empty(Directory.GetFiles(RootPath, "*.tmp"));
    }
}
