using System.Text;
using MarkdownReader.Core.Interfaces;
using MarkdownReader.Core.Models;

namespace MarkdownReader.Core.Services;

public sealed class DocumentService : IDocumentService
{
    static DocumentService()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public async Task<DocumentContent> LoadAsync(string filePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("File path is required.", nameof(filePath));
        }

        var fullPath = Path.GetFullPath(filePath);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException("Document not found.", fullPath);
        }

        byte[] bytes;
        await using (var stream = new FileStream(
            fullPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete,
            81920,
            FileOptions.Asynchronous | FileOptions.SequentialScan))
        {
            using var buffer = new MemoryStream(stream.CanSeek && stream.Length <= 1024 * 1024 ? (int)stream.Length : 0);
            await stream.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
            bytes = buffer.ToArray();
        }

        var (text, encodingName) = Decode(bytes);
        return new DocumentContent(
            fullPath,
            Path.GetFileName(fullPath),
            text,
            encodingName,
            bytes.LongLength,
            File.GetLastWriteTimeUtc(fullPath));
    }

    public async Task SaveAsync(string filePath, string text, string encodingName, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentNullException.ThrowIfNull(text);

        var fullPath = Path.GetFullPath(filePath);
        var directory = Path.GetDirectoryName(fullPath);
        if (string.IsNullOrEmpty(directory))
        {
            throw new InvalidOperationException("Target directory could not be resolved.");
        }

        Directory.CreateDirectory(directory);
        var bytes = EncodeWithBom(text, encodingName);
        var tempPath = Path.Combine(directory, $".{Path.GetFileName(fullPath)}.edit-{Guid.NewGuid():N}.tmp");
        try
        {
            await File.WriteAllBytesAsync(tempPath, bytes, cancellationToken).ConfigureAwait(false);
            File.Move(tempPath, fullPath, overwrite: true);
        }
        catch
        {
            if (File.Exists(tempPath))
            {
                try { File.Delete(tempPath); } catch { /* best-effort temp cleanup */ }
            }

            throw;
        }
    }

    private static byte[] EncodeWithBom(string text, string encodingName)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        Encoding encoding = encodingName switch
        {
            "utf-8-bom" => new UTF8Encoding(true),
            "utf-16-le" => Encoding.Unicode,
            "utf-16-be" => Encoding.BigEndianUnicode,
            "utf-32-le" => new UTF32Encoding(false, true),
            "utf-32-be" => new UTF32Encoding(true, true),
            "gb18030" => Encoding.GetEncoding("GB18030"),
            _ => new UTF8Encoding(false),
        };

        var preamble = encoding.GetPreamble();
        var body = encoding.GetBytes(text);
        if (preamble.Length == 0)
        {
            return body;
        }

        var result = new byte[preamble.Length + body.Length];
        Buffer.BlockCopy(preamble, 0, result, 0, preamble.Length);
        Buffer.BlockCopy(body, 0, result, preamble.Length, body.Length);
        return result;
    }

    private static (string Text, string EncodingName) Decode(byte[] bytes)
    {
        if (bytes.Length == 0)
        {
            return (string.Empty, "utf-8");
        }

        if (StartsWith(bytes, 0xEF, 0xBB, 0xBF))
        {
            return (Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3), "utf-8-bom");
        }

        if (bytes.Length >= 4 && bytes[0] == 0xFF && bytes[1] == 0xFE && bytes[2] == 0x00 && bytes[3] == 0x00)
        {
            return (new UTF32Encoding(false, true).GetString(bytes, 4, bytes.Length - 4), "utf-32-le");
        }

        if (bytes.Length >= 4 && bytes[0] == 0x00 && bytes[1] == 0x00 && bytes[2] == 0xFE && bytes[3] == 0xFF)
        {
            return (new UTF32Encoding(true, true).GetString(bytes, 4, bytes.Length - 4), "utf-32-be");
        }

        if (StartsWith(bytes, 0xFF, 0xFE))
        {
            return (Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2), "utf-16-le");
        }

        if (StartsWith(bytes, 0xFE, 0xFF))
        {
            return (Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2), "utf-16-be");
        }

        try
        {
            return (new UTF8Encoding(false, true).GetString(bytes), "utf-8");
        }
        catch (DecoderFallbackException)
        {
            // Try the common Chinese legacy encoding before falling back to replacement characters.
        }

        try
        {
            var gb18030 = Encoding.GetEncoding(
                "GB18030",
                EncoderFallback.ExceptionFallback,
                DecoderFallback.ExceptionFallback);
            return (gb18030.GetString(bytes), "gb18030");
        }
        catch (Exception ex) when (ex is DecoderFallbackException or ArgumentException or NotSupportedException)
        {
            return (new UTF8Encoding(false, false).GetString(bytes), "utf-8-replacement");
        }
    }

    private static bool StartsWith(byte[] bytes, params byte[] prefix)
    {
        if (bytes.Length < prefix.Length)
        {
            return false;
        }

        for (var i = 0; i < prefix.Length; i++)
        {
            if (bytes[i] != prefix[i])
            {
                return false;
            }
        }

        return true;
    }
}
