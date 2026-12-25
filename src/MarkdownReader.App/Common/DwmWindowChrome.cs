using System.Runtime.InteropServices;
using Avalonia.Controls;

namespace MarkdownReader.App.Common;

public static class DwmWindowChrome
{
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwaBorderColor = 34;
    private const int DwmWindowCornerRound = 2;
    private const int DwmColorNone = unchecked((int)0xFFFFFFFE);
    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoMove = 0x0002;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpFrameChanged = 0x0020;

    public static void ApplyRoundedCornersAndShadow(Window window, bool logResult = false)
    {
        if (!OperatingSystem.IsWindows() || window is null)
        {
            return;
        }

        var hwnd = window.TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        try
        {
            var corner = DwmWindowCornerRound;
            var border = DwmColorNone;
            var cornerHr = DwmSetWindowAttribute(hwnd, DwmwaWindowCornerPreference, ref corner, sizeof(int));
            var borderHr = DwmSetWindowAttribute(hwnd, DwmwaBorderColor, ref border, sizeof(int));
            var margins = new MARGINS { Left = 1, Right = 1, Top = 1, Bottom = 1 };
            DwmExtendFrameIntoClientArea(hwnd, ref margins);
            SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpNoZOrder | SwpNoActivate | SwpFrameChanged);
            if (logResult)
            {
                AppLog.Info($"DWM frame applied for {window.GetType().Name}: cornerHr=0x{cornerHr:X8}, borderHr=0x{borderHr:X8}");
            }
        }
        catch (Exception ex)
        {
            AppLog.Error($"DWM frame apply failed for {window.GetType().Name}", ex);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MARGINS
    {
        public int Left;
        public int Right;
        public int Top;
        public int Bottom;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    [DllImport("dwmapi.dll")]
    private static extern void DwmExtendFrameIntoClientArea(IntPtr hwnd, ref MARGINS margins);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);
}
