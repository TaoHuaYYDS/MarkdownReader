namespace MarkdownReader.Core.Common;

public static class BaseData
{
    public const string AppName = "MarkdownReader";
    public const string DataDirectoryEnvironmentVariable = "MARKDOWNREADER_DATA_DIR";
    public const string AppDataFolderName = "MarkdownReader";
    public const string SettingsFileName = "settings.json";
    public const string WebViewDataFolderName = "webview";
    public const int SettingsSchemaVersion = 1;
    public const int MaxHrefLength = 4096;
    public const int MaxRecentFiles = 10;
    public const int MaxRecentFolders = 10;
    public const int MaxRecentPathLength = 4096;
    public const long LargeDocumentByteThreshold = 5 * 1024 * 1024;
    public const int LargeDocumentLineThreshold = 20000;

    public static readonly IReadOnlySet<string> SupportedDocumentExtensions =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".md", ".markdown", ".mdown", ".txt" };

    public static readonly IReadOnlySet<string> ExplorerDocumentExtensions =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".md", ".markdown", ".mdown" };

    public static readonly IReadOnlySet<string> ImageAssetExtensions =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".png", ".jpg", ".jpeg", ".gif", ".webp", ".svg", ".bmp", ".avif", ".ico",
        };

    public static readonly IReadOnlySet<string> LinkLocalFileExtraExtensions =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".pdf" };

    public static readonly IReadOnlySet<string> IgnoredDirectoryNames =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".git", ".svn", ".hg", "node_modules", "bin", "obj", ".vs", ".idea", ".venv", "venv",
        };
}
