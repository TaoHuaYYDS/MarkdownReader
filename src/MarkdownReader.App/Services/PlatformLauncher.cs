using System.Diagnostics;
using MarkdownReader.App.Common;
using MarkdownReader.App.Interfaces;

namespace MarkdownReader.App.Services;

public sealed class PlatformLauncher : IPlatformLauncher
{
    public Task<bool> OpenUriAsync(Uri uri)
    {
        if (uri is null || uri.Scheme is not ("http" or "https" or "mailto"))
        {
            return Task.FromResult(false);
        }

        return LaunchAsync(uri.AbsoluteUri);
    }

    public Task<bool> OpenFileAsync(string fullPath)
    {
        if (string.IsNullOrWhiteSpace(fullPath) || !File.Exists(fullPath))
        {
            return Task.FromResult(false);
        }

        return LaunchAsync(fullPath);
    }

    public Task<bool> OpenContainingFolderAsync(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return Task.FromResult(false);
        }

        var directory = Path.GetDirectoryName(filePath);
        if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
        {
            AppLog.Info($"Open containing folder skipped, directory missing: {filePath}");
            return Task.FromResult(false);
        }

        var fileExists = File.Exists(filePath);
        try
        {
            ProcessStartInfo info;
            if (OperatingSystem.IsWindows())
            {
                var arguments = fileExists ? $"/select,\"{filePath}\"" : $"\"{directory}\"";
                info = new ProcessStartInfo("explorer.exe", arguments) { UseShellExecute = true };
            }
            else if (OperatingSystem.IsMacOS())
            {
                var arguments = fileExists ? $"-R \"{filePath}\"" : $"\"{directory}\"";
                info = new ProcessStartInfo("open", arguments) { UseShellExecute = true };
            }
            else
            {
                info = new ProcessStartInfo("xdg-open", $"\"{directory}\"") { UseShellExecute = true };
            }

            var process = Process.Start(info);
            return Task.FromResult(process is not null);
        }
        catch (Exception ex)
        {
            AppLog.Error($"Platform launcher failed to reveal file: {filePath}", ex);
            return Task.FromResult(false);
        }
    }

    private static Task<bool> LaunchAsync(string target)
    {
        try
        {
            var process = Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
            return Task.FromResult(process is not null);
        }
        catch (Exception ex)
        {
            AppLog.Error($"Platform launcher failed for target: {target}", ex);
            return Task.FromResult(false);
        }
    }
}
