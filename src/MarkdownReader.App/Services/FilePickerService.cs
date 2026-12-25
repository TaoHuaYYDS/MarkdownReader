using Avalonia.Controls;
using Avalonia.Platform.Storage;
using MarkdownReader.App.Common;
using MarkdownReader.App.Interfaces;

namespace MarkdownReader.App.Services;

public sealed class FilePickerService : IFilePickerService
{
    public async Task<string?> PickMarkdownFileAsync(Window owner)
    {
        try
        {
            var files = await owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = UiText.OpenFileTitle,
                AllowMultiple = false,
                FileTypeFilter =
                [
                    new FilePickerFileType(UiText.MarkdownFileFilterName)
                    {
                        Patterns = ["*.md", "*.markdown", "*.mdown"],
                    },
                ],
            });

            var file = files.Count > 0 ? files[0] : null;
            if (file is null)
            {
                return null;
            }

            var localPath = file.TryGetLocalPath();
            return string.IsNullOrWhiteSpace(localPath) ? file.Path.LocalPath : localPath;
        }
        catch (Exception ex)
        {
            AppLog.Error("File picker failed", ex);
            return null;
        }
    }
}
