namespace MarkdownReader.App.ViewModels;

public sealed class RecentItemViewModel
{
    public RecentItemViewModel(string fullPath, bool isFolder)
    {
        FullPath = fullPath;
        IsFolder = isFolder;
    }

    public string FullPath { get; }

    public bool IsFolder { get; }
}
