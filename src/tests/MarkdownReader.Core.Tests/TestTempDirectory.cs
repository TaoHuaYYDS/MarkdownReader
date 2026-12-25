using MarkdownReader.Core.Interfaces;

namespace MarkdownReader.Core.Tests;

public abstract class TestTempDirectory : IDisposable
{
    protected string BasePath { get; }

    protected string RootPath { get; }

    protected TestTempDirectory()
    {
        var srcRoot = LocateSourceRoot();
        BasePath = Path.Combine(srcRoot, ".tmp", "unit-test-runs", Guid.NewGuid().ToString("N"));
        RootPath = Path.Combine(BasePath, "root");
        Directory.CreateDirectory(RootPath);
    }

    protected string TouchFile(string relativePath, string? content = "test", string? baseDir = null)
    {
        var path = Path.Combine(baseDir ?? RootPath, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content ?? string.Empty);
        return path;
    }

    protected string WriteBytes(string relativePath, byte[] bytes)
    {
        var path = Path.Combine(RootPath, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, bytes);
        return path;
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(BasePath))
            {
                // Direct permanent deletion (never moves test files to recycle bin).
                Directory.Delete(BasePath, recursive: true);
            }
        }
        catch
        {
            // Best-effort cleanup must never mask test results.
        }
    }

    private static string LocateSourceRoot()
    {
        DirectoryInfo? dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "MarkdownReader.sln")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("Could not locate src/MarkdownReader.sln for test temp directory.");
    }
}

internal sealed class FakeRuntimePathProvider : IRuntimePathProvider
{
    public FakeRuntimePathProvider(string dataRoot)
    {
        DataRoot = dataRoot;
        SettingsFilePath = Path.Combine(dataRoot, "settings.json");
        WebViewDataDirectory = Path.Combine(dataRoot, "webview");
    }

    public string DataRoot { get; }

    public string SettingsFilePath { get; }

    public string WebViewDataDirectory { get; }
}
