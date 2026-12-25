using MarkdownReader.Core.Models;

namespace MarkdownReader.Core.Interfaces;

public interface IDocumentService
{
    Task<DocumentContent> LoadAsync(string filePath, CancellationToken cancellationToken = default);
    Task SaveAsync(string filePath, string text, string encodingName, CancellationToken cancellationToken = default);
}
