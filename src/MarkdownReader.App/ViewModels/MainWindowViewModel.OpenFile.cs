using Avalonia.Controls;
using MarkdownReader.App.Common;
using MarkdownReader.App.Interfaces;

namespace MarkdownReader.App.ViewModels;

public sealed partial class MainWindowViewModel
{
    private readonly IFilePickerService _filePicker;

    public async Task OpenFileAsync(Window owner)
    {
        string? selected;
        try
        {
            selected = await _filePicker.PickMarkdownFileAsync(owner);
        }
        catch (Exception ex)
        {
            AppLog.Error("Open file picker failed", ex);
            selected = null;
        }

        if (string.IsNullOrWhiteSpace(selected))
        {
            AppLog.Info("Open file selection canceled");
            return;
        }

        await OpenFilePathAsync(selected);
    }

    public async Task OpenFilePathAsync(string filePath, bool skipDirtyCheck = false)
    {
        if (!skipDirtyCheck && IsDirty)
        {
            if (!await ConfirmBeforeLosingChangesAsync())
            {
                AppLog.Info($"Open file canceled due to unsaved changes: {filePath}");
                return;
            }
        }

        if (!TryNormalizeMarkdownPath(filePath, out var fullPath))
        {
            AppLog.Info($"Open single file rejected (missing or unsupported extension): {filePath}");
            ShowNotice(UiText.UnsupportedMarkdownFile);
            return;
        }

        AppLog.Info($"Opening single Markdown file directly: {fullPath}");
        var parentDir = Path.GetDirectoryName(fullPath);
        if (string.IsNullOrWhiteSpace(parentDir))
        {
            ShowNotice(UiText.FolderOpenFailed);
            return;
        }

        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var sameRoot = !string.IsNullOrWhiteSpace(_rootPath)
            && string.Equals(Path.TrimEndingDirectorySeparator(_rootPath), Path.TrimEndingDirectorySeparator(parentDir), comparison);

        if (!sameRoot)
        {
            if (!await TryOpenFolderCoreAsync(parentDir, isAuto: true))
            {
                AppLog.Error($"Failed to load containing folder tree (still opening document): {parentDir}");
                _rootPath = parentDir;
                _readerServer.SetRoot(parentDir);
                _settings.LastFolderPath = parentDir;
                ScheduleSettingsSave();
                RecordRecentFolder(parentDir);
            }
        }

        await OpenDocumentAsync(fullPath, null, skipDirtyCheck: true);
    }

    public async Task OpenStartupPathAsync(string? startupPath)
    {
        var path = startupPath?.Trim().Trim('"');
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        if (!await ConfirmBeforeLosingChangesAsync())
        {
            AppLog.Info("Startup path open canceled due to unsaved changes");
            return;
        }

        AppLog.Info($"Opening startup path argument: {path}");
        if (Directory.Exists(path))
        {
            if (!await TryOpenFolderCoreAsync(path, isAuto: true))
            {
                AppLog.Error($"Startup folder path failed to load: {path}");
                ShowNotice(UiText.FolderOpenFailed);
            }

            return;
        }

        if (File.Exists(path))
        {
            await OpenFilePathAsync(path);
            return;
        }

        AppLog.Error($"Startup path does not exist: {path}");
        ShowNotice(UiText.StartupPathNotFound);
    }

    private static bool TryNormalizeMarkdownPath(string? filePath, out string fullPath)
    {
        fullPath = string.Empty;
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return false;
        }

        try
        {
            fullPath = Path.GetFullPath(filePath.Trim().Trim('"'));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }

        return File.Exists(fullPath) && MarkdownReader.Core.Common.BaseData.ExplorerDocumentExtensions.Contains(Path.GetExtension(fullPath));
    }
}
