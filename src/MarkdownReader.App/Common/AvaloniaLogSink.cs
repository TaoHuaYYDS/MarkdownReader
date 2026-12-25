using Avalonia.Logging;

namespace MarkdownReader.App.Common;

public sealed class AvaloniaLogSink : ILogSink
{
    public bool IsEnabled(LogEventLevel level, string area)
    {
        return level >= LogEventLevel.Warning
            || (level >= LogEventLevel.Information && area.Contains("WebView", StringComparison.OrdinalIgnoreCase));
    }

    public void Log(LogEventLevel level, string area, object? source, string message)
    {
        AppLog.Info($"[Avalonia {level}][{area}] {message} (source={source?.GetType().Name})");
    }

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues)
    {
        try
        {
            var values = propertyValues.Length == 0 ? string.Empty : " | args=" + string.Join(", ", propertyValues.Select(v => v?.ToString() ?? "null"));
            AppLog.Info($"[Avalonia {level}][{area}] {messageTemplate}{values} (source={source?.GetType().Name})");
        }
        catch (Exception ex)
        {
            AppLog.Error("Avalonia log sink failed", ex);
        }
    }
}
