using MarkdownReader.Core.Models;

namespace MarkdownReader.App.Interfaces;

public interface IReaderAssetServer : IAsyncDisposable
{
    Uri? BaseUri { get; }
    string? CurrentDocumentId { get; }
    Task StartAsync(CancellationToken cancellationToken = default);
    Task StopAsync();
    void SetRoot(string? rootPath);
    void SetDocument(DocumentContent? document);
    void SetTheme(ThemeSnapshot theme);
}
