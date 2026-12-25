namespace MarkdownReader.App.Interfaces;

public interface IPlatformLauncher
{
    Task<bool> OpenUriAsync(Uri uri);
    Task<bool> OpenFileAsync(string fullPath);
    Task<bool> OpenContainingFolderAsync(string filePath);
}
