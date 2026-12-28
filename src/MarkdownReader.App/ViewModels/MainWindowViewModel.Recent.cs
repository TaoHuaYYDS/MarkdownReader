using System.Collections.ObjectModel;
using MarkdownReader.App.Common;
using CoreBaseData = MarkdownReader.Core.Common.BaseData;

namespace MarkdownReader.App.ViewModels;

public sealed partial class MainWindowViewModel
{
    private bool _hasRecentFiles;
    private bool _hasRecentFolders;

    public ObservableCollection<RecentItemViewModel> RecentFiles { get; } = new();

    public ObservableCollection<RecentItemViewModel> RecentFolders { get; } = new();

    public bool HasRecentItems => HasRecentFiles || HasRecentFolders;

    public bool ShowRecentDivider => HasRecentFiles && HasRecentFolders;

    public bool HasRecentFiles
    {
        get => _hasRecentFiles;
        private set
        {
            if (SetProperty(ref _hasRecentFiles, value))
            {
                OnPropertyChanged(nameof(HasRecentItems));
                OnPropertyChanged(nameof(ShowRecentDivider));
            }
        }
    }

    public bool HasRecentFolders
    {
        get => _hasRecentFolders;
        private set
        {
            if (SetProperty(ref _hasRecentFolders, value))
            {
                OnPropertyChanged(nameof(HasRecentItems));
                OnPropertyChanged(nameof(ShowRecentDivider));
            }
        }
    }

    public async Task<bool> OpenRecentItemAsync(RecentItemViewModel item)
    {
        return item.IsFolder
            ? await OpenRecentFolderAsync(item.FullPath)
            : await OpenRecentFileAsync(item.FullPath);
    }

    public void ClearRecentHistory()
    {
        if (_settings.RecentFiles.Count == 0 && _settings.RecentFolders.Count == 0)
        {
            return;
        }

        _settings.RecentFiles.Clear();
        _settings.RecentFolders.Clear();
        RebuildRecentFiles();
        RebuildRecentFolders();
        ScheduleSettingsSave();
        AppLog.Info("Recent history cleared");
    }

    private void InitializeRecentCollections()
    {
        RebuildRecentFiles();
        RebuildRecentFolders();
    }

    private void RebuildRecentFiles()
    {
        RecentFiles.Clear();
        foreach (var path in _settings.RecentFiles)
        {
            RecentFiles.Add(new RecentItemViewModel(path, isFolder: false));
        }

        HasRecentFiles = RecentFiles.Count > 0;
    }

    private void RebuildRecentFolders()
    {
        RecentFolders.Clear();
        foreach (var path in _settings.RecentFolders)
        {
            RecentFolders.Add(new RecentItemViewModel(path, isFolder: true));
        }

        HasRecentFolders = RecentFolders.Count > 0;
    }

    private void RecordRecentFile(string? filePath)
    {
        if (!TryNormalizeRecentFile(filePath, out var normalized))
        {
            return;
        }

        var parentFolder = Path.GetDirectoryName(normalized);
        if (!string.IsNullOrWhiteSpace(parentFolder))
        {
            RecordRecentFolder(parentFolder);
        }

        if (AddRecentPath(_settings.RecentFiles, normalized, CoreBaseData.MaxRecentFiles))
        {
            RebuildRecentFiles();
            ScheduleSettingsSave();
        }
    }

    private void RecordRecentFolder(string? folderPath)
    {
        if (!TryNormalizeRecentFolder(folderPath, out var normalized))
        {
            return;
        }

        if (AddRecentPath(_settings.RecentFolders, normalized, CoreBaseData.MaxRecentFolders))
        {
            RebuildRecentFolders();
            ScheduleSettingsSave();
        }
    }

    private async Task<bool> OpenRecentFolderAsync(string path)
    {
        if (!Directory.Exists(path))
        {
            RemoveRecentFolder(path);
            ShowNotice(UiText.RecentFolderUnavailable);
            return false;
        }

        if (IsDirty && !await ConfirmBeforeLosingChangesAsync())
        {
            return false;
        }

        if (!await TryOpenFolderCoreAsync(path, isAuto: false))
        {
            ShowNotice(Explorer.LastError ?? UiText.FolderOpenFailed);
            return false;
        }

        return true;
    }

    private async Task<bool> OpenRecentFileAsync(string path)
    {
        if (!File.Exists(path) || !CoreBaseData.ExplorerDocumentExtensions.Contains(Path.GetExtension(path)))
        {
            RemoveRecentFile(path);
            ShowNotice(UiText.RecentFileUnavailable);
            return false;
        }

        if (IsDirty && !await ConfirmBeforeLosingChangesAsync())
        {
            return false;
        }

        await OpenFilePathAsync(path, skipDirtyCheck: true);
        return true;
    }

    private void RemoveRecentFile(string path)
    {
        if (RemoveRecentPath(_settings.RecentFiles, path))
        {
            RebuildRecentFiles();
            ScheduleSettingsSave();
        }
    }

    private void RemoveRecentFolder(string path)
    {
        if (RemoveRecentPath(_settings.RecentFolders, path))
        {
            RebuildRecentFolders();
            ScheduleSettingsSave();
        }
    }

    private static bool AddRecentPath(List<string> list, string normalizedPath, int maxCount)
    {
        var comparer = RecentPathComparer;
        var existingIndex = list.FindIndex(item => comparer.Equals(item, normalizedPath));
        if (existingIndex == 0)
        {
            return false;
        }

        if (existingIndex > 0)
        {
            list.RemoveAt(existingIndex);
        }

        list.Insert(0, normalizedPath);
        if (list.Count > maxCount)
        {
            list.RemoveRange(maxCount, list.Count - maxCount);
        }

        return true;
    }

    private static bool RemoveRecentPath(List<string> list, string path)
    {
        var comparer = RecentPathComparer;
        var removed = false;
        for (var i = list.Count - 1; i >= 0; i--)
        {
            if (comparer.Equals(list[i], path))
            {
                list.RemoveAt(i);
                removed = true;
            }
        }

        return removed;
    }

    private static StringComparer RecentPathComparer =>
        OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    private static bool TryNormalizeRecentFile(string? path, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        try
        {
            normalized = Path.GetFullPath(path.Trim());
            return true;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }
    }

    private static bool TryNormalizeRecentFolder(string? path, out string normalized)
    {
        if (!TryNormalizeRecentFile(path, out var fullPath))
        {
            normalized = string.Empty;
            return false;
        }

        normalized = Path.TrimEndingDirectorySeparator(fullPath);
        return !string.IsNullOrWhiteSpace(normalized);
    }
}
