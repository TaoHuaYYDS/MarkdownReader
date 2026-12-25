namespace MarkdownReader.Core.Interfaces;

public interface IRuntimePathProvider
{
    string DataRoot { get; }
    string SettingsFilePath { get; }
    string WebViewDataDirectory { get; }
}
