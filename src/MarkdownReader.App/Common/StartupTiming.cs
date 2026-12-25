using System.Diagnostics;

namespace MarkdownReader.App.Common;

public static class StartupTiming
{
    private static readonly Stopwatch Clock = Stopwatch.StartNew();
    private static readonly DateTime ProcessStartUtc = Process.GetCurrentProcess().StartTime.ToUniversalTime();
    private static long _lastElapsed;

    public static void Mark(string stage)
    {
        var elapsed = Clock.ElapsedMilliseconds;
        var delta = elapsed - Interlocked.Exchange(ref _lastElapsed, elapsed);
        var processAge = (DateTime.UtcNow - ProcessStartUtc).TotalMilliseconds;
        AppLog.Info($"Startup timing: {stage} at +{elapsed}ms from Main (step +{delta}ms, process age {processAge:F0}ms)");
    }
}
