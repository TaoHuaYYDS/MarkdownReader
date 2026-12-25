using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32;
using MarkdownReader.App.Common;
using MarkdownReader.App.Interfaces;

namespace MarkdownReader.App.Services;

public sealed class WindowsContextMenuService : IContextMenuService
{
    private const string SubKeyLeaf = "MarkdownReader";
    private const string BackgroundKeyPath = @"Software\Classes\Directory\Background\shell\" + SubKeyLeaf;
    private const string ProgId = "MarkdownReader.md";
    private const string ProgIdKeyPath = @"Software\Classes\" + ProgId;
    private const string ApplicationsKeyPath = @"Software\Classes\Applications\MarkdownReader.exe";
    private const string CapabilitiesKeyPath = @"Software\MarkdownReader\Capabilities";
    private const string RegisteredAppsKeyPath = @"Software\RegisteredApplications";
    private const string RegisteredAppValueName = "Markdown Reader";
    private const int ShcneAssocChanged = 0x08000000;
    private const uint ShcnfIdList = 0x0000;
    private static readonly string[] MarkdownExtensions = [".md", ".markdown", ".mdown"];

    [DllImport("shell32.dll")]
    private static extern void SHChangeNotify(int wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

    public bool IsSupported => OperatingSystem.IsWindows();

    public bool IsBackgroundMenuEnabled()
    {
        return OperatingSystem.IsWindows() && IsMenuKeyForCurrentExe(BackgroundKeyPath);
    }

    public bool IsFileMenuEnabled()
    {
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        foreach (var extension in MarkdownExtensions)
        {
            if (!IsMenuKeyForCurrentExe(BuildFileMenuKeyPath(extension)))
            {
                return false;
            }
        }

        return true;
    }

    public bool IsFileAssociationCandidateEnabled()
    {
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        if (!IsShellOpenCommandForCurrentExe(ProgIdKeyPath) || !IsShellOpenCommandForCurrentExe(ApplicationsKeyPath))
        {
            return false;
        }

        using var registeredApps = Registry.CurrentUser.OpenSubKey(RegisteredAppsKeyPath);
        if (!string.Equals(registeredApps?.GetValue(RegisteredAppValueName) as string, CapabilitiesKeyPath, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        foreach (var extension in MarkdownExtensions)
        {
            using var openWith = Registry.CurrentUser.OpenSubKey($@"Software\Classes\{extension}\OpenWithProgids");
            if (openWith?.GetValue(ProgId) is null)
            {
                return false;
            }
        }

        return true;
    }

    public void SetBackgroundMenuEnabled(bool enabled)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        if (enabled)
        {
            WriteMenuKey(BackgroundKeyPath, UiText.ContextMenuBackgroundLabel, "%V");
        }
        else
        {
            Registry.CurrentUser.DeleteSubKeyTree(BackgroundKeyPath, throwOnMissingSubKey: false);
        }

        NotifyAssociationChanged();
        AppLog.Info($"Background context menu set to {(enabled ? "enabled" : "disabled")}: {BackgroundKeyPath}");
    }

    public void SetFileMenuEnabled(bool enabled)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        foreach (var extension in MarkdownExtensions)
        {
            var keyPath = BuildFileMenuKeyPath(extension);
            if (enabled)
            {
                WriteMenuKey(keyPath, UiText.ContextMenuFileLabel, "%1");
            }
            else
            {
                Registry.CurrentUser.DeleteSubKeyTree(keyPath, throwOnMissingSubKey: false);
            }
        }

        NotifyAssociationChanged();
        AppLog.Info($"Markdown file context menu set to {(enabled ? "enabled" : "disabled")} for {string.Join(", ", MarkdownExtensions)}");
    }

    public void SetFileAssociationCandidateEnabled(bool enabled)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        if (enabled)
        {
            WriteAssociationCandidate();
        }
        else
        {
            DeleteAssociationCandidate();
        }

        NotifyAssociationChanged();
        AppLog.Info($"Default open candidate registration set to {(enabled ? "enabled" : "disabled")}");
    }

    private static string BuildFileMenuKeyPath(string extension) =>
        $@"Software\Classes\SystemFileAssociations\{extension}\shell\{SubKeyLeaf}";

    private static string GetExecutablePath()
    {
        var processPath = Environment.ProcessPath;
        if (!string.IsNullOrWhiteSpace(processPath) && File.Exists(processPath))
        {
            return processPath;
        }

        return Path.Combine(AppContext.BaseDirectory, "Markdown Reader.exe");
    }

    [SupportedOSPlatform("windows")]
    private static bool IsMenuKeyForCurrentExe(string keyPath)
    {
        using var key = Registry.CurrentUser.OpenSubKey(keyPath);
        if (key is null)
        {
            return false;
        }

        using var commandKey = key.OpenSubKey("command");
        var command = commandKey?.GetValue(null) as string;
        return IsCommandForCurrentExe(command);
    }

    [SupportedOSPlatform("windows")]
    private static bool IsShellOpenCommandForCurrentExe(string rootKeyPath)
    {
        using var commandKey = Registry.CurrentUser.OpenSubKey(rootKeyPath + @"\shell\open\command");
        var command = commandKey?.GetValue(null) as string;
        return IsCommandForCurrentExe(command);
    }

    private static bool IsCommandForCurrentExe(string? command) =>
        !string.IsNullOrWhiteSpace(command) && command.Contains(GetExecutablePath(), StringComparison.OrdinalIgnoreCase);

    [SupportedOSPlatform("windows")]
    private static void WriteMenuKey(string keyPath, string label, string argumentToken)
    {
        var exePath = GetExecutablePath();
        using var key = Registry.CurrentUser.CreateSubKey(keyPath, writable: true);
        key.SetValue(null, label, RegistryValueKind.String);
        key.SetValue("Icon", exePath, RegistryValueKind.String);
        using var commandKey = key.CreateSubKey("command", writable: true);
        commandKey.SetValue(null, $"\"{exePath}\" \"{argumentToken}\"", RegistryValueKind.String);
    }

    [SupportedOSPlatform("windows")]
    private static void WriteAssociationCandidate()
    {
        var exePath = GetExecutablePath();
        var iconPath = exePath + ",0";
        var openCommand = $"\"{exePath}\" \"%1\"";

        using (var progIdKey = Registry.CurrentUser.CreateSubKey(ProgIdKeyPath, writable: true))
        {
            progIdKey.SetValue(null, UiText.AssociationProgIdDescription, RegistryValueKind.String);
            using var defaultIcon = progIdKey.CreateSubKey("DefaultIcon", writable: true);
            defaultIcon.SetValue(null, iconPath, RegistryValueKind.String);
            using (var shellOpen = progIdKey.CreateSubKey(@"shell\open", writable: true))
            {
                shellOpen.SetValue(null, UiText.ContextMenuFileLabel, RegistryValueKind.String);
            }

            using var shellOpenCommand = progIdKey.CreateSubKey(@"shell\open\command", writable: true);
            shellOpenCommand.SetValue(null, openCommand, RegistryValueKind.String);
        }

        using (var appKey = Registry.CurrentUser.CreateSubKey(ApplicationsKeyPath, writable: true))
        {
            appKey.SetValue(null, UiText.ContextMenuFileLabel, RegistryValueKind.String);
            appKey.SetValue("FriendlyAppName", "Markdown Reader", RegistryValueKind.String);
            using var defaultIcon = appKey.CreateSubKey("DefaultIcon", writable: true);
            defaultIcon.SetValue(null, iconPath, RegistryValueKind.String);
            using var shellOpenCommand = appKey.CreateSubKey(@"shell\open\command", writable: true);
            shellOpenCommand.SetValue(null, openCommand, RegistryValueKind.String);
            using var fileAssociations = appKey.CreateSubKey(@"Capabilities\FileAssociations", writable: true);
            WriteExtensionMap(fileAssociations);
        }

        using (var capabilities = Registry.CurrentUser.CreateSubKey(CapabilitiesKeyPath, writable: true))
        {
            capabilities.SetValue("ApplicationName", "Markdown Reader", RegistryValueKind.String);
            capabilities.SetValue("ApplicationDescription", UiText.AssociationAppDescription, RegistryValueKind.String);
            capabilities.SetValue("ApplicationIcon", iconPath, RegistryValueKind.String);
            using var fileAssociations = capabilities.CreateSubKey("FileAssociations", writable: true);
            WriteExtensionMap(fileAssociations);
        }

        using (var registeredApps = Registry.CurrentUser.CreateSubKey(RegisteredAppsKeyPath, writable: true))
        {
            registeredApps.SetValue(RegisteredAppValueName, CapabilitiesKeyPath, RegistryValueKind.String);
        }

        foreach (var extension in MarkdownExtensions)
        {
            using var openWith = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{extension}\OpenWithProgids", writable: true);
            openWith.SetValue(ProgId, Array.Empty<byte>(), RegistryValueKind.None);
        }
    }

    [SupportedOSPlatform("windows")]
    private static void DeleteAssociationCandidate()
    {
        Registry.CurrentUser.DeleteSubKeyTree(ProgIdKeyPath, throwOnMissingSubKey: false);
        Registry.CurrentUser.DeleteSubKeyTree(ApplicationsKeyPath, throwOnMissingSubKey: false);
        Registry.CurrentUser.DeleteSubKeyTree(CapabilitiesKeyPath, throwOnMissingSubKey: false);

        try
        {
            using var softwareKey = Registry.CurrentUser.OpenSubKey("Software", writable: true);
            softwareKey?.DeleteSubKey("MarkdownReader", throwOnMissingSubKey: false);
        }
        catch (IOException)
        {
            // Parent key not empty; leave untouched.
        }

        using (var registeredApps = Registry.CurrentUser.OpenSubKey(RegisteredAppsKeyPath, writable: true))
        {
            registeredApps?.DeleteValue(RegisteredAppValueName, throwOnMissingValue: false);
        }

        foreach (var extension in MarkdownExtensions)
        {
            using var openWith = Registry.CurrentUser.OpenSubKey($@"Software\Classes\{extension}\OpenWithProgids", writable: true);
            openWith?.DeleteValue(ProgId, throwOnMissingValue: false);
        }
    }

    [SupportedOSPlatform("windows")]
    private static void WriteExtensionMap(RegistryKey fileAssociations)
    {
        foreach (var extension in MarkdownExtensions)
        {
            fileAssociations.SetValue(extension, ProgId, RegistryValueKind.String);
        }
    }

    [SupportedOSPlatform("windows")]
    private static void NotifyAssociationChanged()
    {
        try
        {
            SHChangeNotify(ShcneAssocChanged, ShcnfIdList, IntPtr.Zero, IntPtr.Zero);
        }
        catch (Exception ex)
        {
            AppLog.Error("SHChangeNotify failed", ex);
        }
    }
}
