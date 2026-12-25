using Avalonia;
using MarkdownReader.App.Common;

namespace MarkdownReader.App;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        StartupTiming.Mark("Program.Main entered");
        var builder = BuildAvaloniaApp();
        StartupTiming.Mark("AppBuilder platform configured");
        builder.StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace(Avalonia.Logging.LogEventLevel.Information);
    }
}
