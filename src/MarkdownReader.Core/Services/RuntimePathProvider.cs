using MarkdownReader.Core.Common;
using MarkdownReader.Core.Interfaces;

namespace MarkdownReader.Core.Services;

public sealed class RuntimePathProvider : IRuntimePathProvider
{
    public RuntimePathProvider()
    {
        var configured = Environment.GetEnvironmentVariable(BaseData.DataDirectoryEnvironmentVariable);
        if (!string.IsNullOrWhiteSpace(configured) && Path.IsPathRooted(configured))
        {
            try
            {
                DataRoot = Path.GetFullPath(configured);
                return;
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                // Fall through to the standard application data directory.
            }
        }

        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        if (string.IsNullOrWhiteSpace(appData))
        {
            appData = AppContext.BaseDirectory;
        }

        DataRoot = Path.Combine(appData, BaseData.AppDataFolderName);
    }

    public string DataRoot { get; }

    public string SettingsFilePath => Path.Combine(DataRoot, BaseData.SettingsFileName);

    public string WebViewDataDirectory => Path.Combine(DataRoot, BaseData.WebViewDataFolderName);
}
