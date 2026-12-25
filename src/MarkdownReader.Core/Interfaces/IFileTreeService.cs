using MarkdownReader.Core.Models;

namespace MarkdownReader.Core.Interfaces;

public interface IFileTreeService
{
    Task<FileTreeLoadResult> GetChildrenAsync(string directoryPath, CancellationToken cancellationToken = default);
}
