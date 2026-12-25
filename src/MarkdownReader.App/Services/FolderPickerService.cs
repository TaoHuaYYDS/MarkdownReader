using Avalonia.Controls;
using Avalonia.Platform.Storage;
using MarkdownReader.App.Common;
using MarkdownReader.App.Interfaces;

namespace MarkdownReader.App.Services;

public sealed class FolderPickerService : IFolderPickerService
{
    public async Task<string?> PickFolderAsync(Window owner)
    {
        try
        {
            var folders = await owner.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
            {
                Title = UiText.OpenFolderTitle,
                AllowMultiple = false,
            });

            var folder = folders.Count > 0 ? folders[0] : null;
            if (folder is null)
            {
                return null;
            }

            var localPath = folder.TryGetLocalPath();
            return string.IsNullOrWhiteSpace(localPath) ? folder.Path.LocalPath : localPath;
        }
        catch (Exception ex)
        {
            AppLog.Error("Folder picker failed", ex);
            return null;
        }
    }
}
