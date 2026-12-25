using MarkdownReader.Core.Models;

namespace MarkdownReader.Core.Interfaces;

public interface ISettingsService
{
    Task<SettingsLoadResult> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default);
}
