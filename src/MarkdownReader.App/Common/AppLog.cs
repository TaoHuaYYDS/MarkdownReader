namespace MarkdownReader.App.Common;

public static class AppLog
{
    public static void Info(string message)
    {
        try
        {
            LoggerHelp.Instance().Info(message);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AppLog:Info] {message} ({ex.Message})");
        }
    }

    public static void Debug(string message)
    {
        try
        {
            LoggerHelp.Instance().Debug(message);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AppLog:Debug] {message} ({ex.Message})");
        }
    }

    public static void Error(string message)
    {
        try
        {
            LoggerHelp.Instance().Error(message);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AppLog:Error] {message} ({ex.Message})");
        }
    }

    public static void Error(Exception exception)
    {
        try
        {
            LoggerHelp.Instance().Error(exception);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AppLog:Error] {exception} (logger failed: {ex.Message})");
        }
    }

    public static void Error(string message, Exception exception)
    {
        try
        {
            LoggerHelp.Instance().Error($"{message}: {exception}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AppLog:Error] {message}: {exception} (logger failed: {ex.Message})");
        }
    }
}
