using System.Runtime.InteropServices;
using Avalonia.Controls;
using MarkdownReader.App.Common;

namespace MarkdownReader.App.Views;

public partial class MainWindow
{
    private const uint WmGetMinMaxInfo = 0x0024;
    private const uint MonitorDefaultToNearest = 2;

    private bool _chromeInitialized;

    private void InitializeWindowChrome()
    {
        if (_chromeInitialized || !OperatingSystem.IsWindows())
        {
            return;
        }

        _chromeInitialized = true;
        try
        {
            Win32Properties.AddWndProcHookCallback(this, OnWindowChromeHook);
            ApplyDwmFrame(true);
            AppLog.Info("Window chrome initialized (WindowDecorations=None, custom resize grips)");
        }
        catch (Exception ex)
        {
            AppLog.Error("Window chrome initialization failed", ex);
        }
    }

    private IntPtr OnWindowChromeHook(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmGetMinMaxInfo && lParam != IntPtr.Zero && TryGetWorkArea(hWnd, out var workArea))
        {
            // Only constrains maximize bounds to the monitor work area so the taskbar stays visible.
            WriteInt(lParam, 16, workArea.Left - GetMonitorLeft(hWnd));
            WriteInt(lParam, 20, workArea.Top - GetMonitorTop(hWnd));
            WriteInt(lParam, 8, workArea.Right - workArea.Left);
            WriteInt(lParam, 12, workArea.Bottom - workArea.Top);
            handled = true;
        }

        return IntPtr.Zero;
    }

    private static int GetMonitorLeft(IntPtr hWnd)
    {
        return TryGetMonitorRect(hWnd, out var rect) ? rect.Left : 0;
    }

    private static int GetMonitorTop(IntPtr hWnd)
    {
        return TryGetMonitorRect(hWnd, out var rect) ? rect.Top : 0;
    }

    private static bool TryGetWorkArea(IntPtr hWnd, out RECT workArea)
    {
        workArea = new RECT();
        if (!TryGetMonitorInfo(hWnd, out var info))
        {
            return false;
        }

        workArea = info.rcWork;
        return true;
    }

    private static bool TryGetMonitorRect(IntPtr hWnd, out RECT monitorRect)
    {
        monitorRect = new RECT();
        if (!TryGetMonitorInfo(hWnd, out var info))
        {
            return false;
        }

        monitorRect = info.rcMonitor;
        return true;
    }

    private static bool TryGetMonitorInfo(IntPtr hWnd, out MONITORINFO info)
    {
        info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        var monitor = MonitorFromWindow(hWnd, MonitorDefaultToNearest);
        return monitor != IntPtr.Zero && GetMonitorInfo(monitor, ref info);
    }

    private static void WriteInt(IntPtr address, int offset, int value)
    {
        Marshal.WriteInt32(address, offset, value);
    }

    protected override void OnPropertyChanged(Avalonia.AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == WindowStateProperty)
        {
            _ = LogWindowGeometryLaterAsync();
        }
    }

    private async Task LogWindowGeometryLaterAsync()
    {
        try
        {
            await Task.Delay(TimeSpan.FromMilliseconds(350));
            ApplyDwmFrame(false);
            LogWindowGeometryNow();
        }
        catch (Exception ex)
        {
            AppLog.Error("Window geometry logging failed", ex);
        }
    }

    private void ApplyDwmFrame(bool logResult)
    {
        DwmWindowChrome.ApplyRoundedCornersAndShadow(this, logResult);
        if (logResult)
        {
            LogWindowGeometryNow();
        }
    }

    private void LogWindowGeometryNow()
    {
        var hwnd = TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
        if (hwnd != IntPtr.Zero && GetWindowRect(hwnd, out var winRect) && GetClientRect(hwnd, out var clientRect))
        {
            AppLog.Info($"Window state={WindowState}, pos=({Position.X},{Position.Y}), size=({Width:F0}x{Height:F0}), "
                + $"client=({clientRect.Right - clientRect.Left}x{clientRect.Bottom - clientRect.Top}), "
                + $"win=({winRect.Right - winRect.Left}x{winRect.Bottom - winRect.Top})");
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    private static extern bool GetClientRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);
}
