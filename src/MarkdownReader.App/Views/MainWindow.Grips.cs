using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace MarkdownReader.App.Views;

public partial class MainWindow
{
    [Flags]
    private enum ResizeDirection
    {
        None = 0,
        North = 1,
        South = 2,
        West = 4,
        East = 8,
        NorthWest = North | West,
        NorthEast = North | East,
        SouthWest = South | West,
        SouthEast = South | East,
    }

    private ResizeDirection _resizeDirection;
    private double _resizeOriginScreenX;
    private double _resizeOriginScreenY;
    private double _resizeOriginLeftPx;
    private double _resizeOriginTopPx;
    private double _resizeOriginWidthPx;
    private double _resizeOriginHeightPx;

    private void InitializeResizeCursors()
    {
        SetGripCursor(GripNorth, StandardCursorType.SizeNorthSouth);
        SetGripCursor(GripSouth, StandardCursorType.SizeNorthSouth);
        SetGripCursor(GripWest, StandardCursorType.SizeWestEast);
        SetGripCursor(GripEast, StandardCursorType.SizeWestEast);
        SetGripCursor(GripNorthWest, StandardCursorType.SizeAll);
        SetGripCursor(GripNorthEast, StandardCursorType.SizeAll);
        SetGripCursor(GripSouthWest, StandardCursorType.SizeAll);
        SetGripCursor(GripSouthEast, StandardCursorType.SizeAll);
    }

    private void SetGripCursor(Control grip, StandardCursorType type)
    {
        grip.Cursor = new Cursor(type);
    }

    private void OnResizeGripPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Border border || WindowState != Avalonia.Controls.WindowState.Normal
            || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed
            || !Enum.TryParse<ResizeDirection>(border.Tag as string, out var direction))
        {
            return;
        }

        var scaling = RenderScaling;
        var local = e.GetPosition(this);
        _resizeDirection = direction;
        _resizeOriginLeftPx = Position.X;
        _resizeOriginTopPx = Position.Y;
        _resizeOriginWidthPx = Width * scaling;
        _resizeOriginHeightPx = Height * scaling;
        _resizeOriginScreenX = _resizeOriginLeftPx + local.X * scaling;
        _resizeOriginScreenY = _resizeOriginTopPx + local.Y * scaling;
        e.Pointer.Capture(border);
        e.Handled = true;
    }

    private void OnResizeGripPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_resizeDirection == ResizeDirection.None)
        {
            return;
        }

        var scaling = RenderScaling;
        var local = e.GetPosition(this);
        var currentX = Position.X + local.X * scaling;
        var currentY = Position.Y + local.Y * scaling;
        var dx = currentX - _resizeOriginScreenX;
        var dy = currentY - _resizeOriginScreenY;

        var minW = MinWidth * scaling;
        var minH = MinHeight * scaling;
        var maxW = double.IsInfinity(MaxWidth) ? double.MaxValue : MaxWidth * scaling;
        var maxH = double.IsInfinity(MaxHeight) ? double.MaxValue : MaxHeight * scaling;

        var left = _resizeOriginLeftPx;
        var top = _resizeOriginTopPx;
        var width = _resizeOriginWidthPx;
        var height = _resizeOriginHeightPx;
        var right = left + width;
        var bottom = top + height;

        if ((_resizeDirection & ResizeDirection.West) != 0)
        {
            left = Math.Clamp(_resizeOriginLeftPx + dx, right - maxW, right - minW);
            width = right - left;
        }
        else if ((_resizeDirection & ResizeDirection.East) != 0)
        {
            width = Math.Clamp(_resizeOriginWidthPx + dx, minW, maxW);
        }

        if ((_resizeDirection & ResizeDirection.North) != 0)
        {
            top = Math.Clamp(_resizeOriginTopPx + dy, bottom - maxH, bottom - minH);
            height = bottom - top;
        }
        else if ((_resizeDirection & ResizeDirection.South) != 0)
        {
            height = Math.Clamp(_resizeOriginHeightPx + dy, minH, maxH);
        }

        Width = width / scaling;
        Height = height / scaling;
        Position = new PixelPoint((int)Math.Round(left), (int)Math.Round(top));
        e.Handled = true;
    }

    private void OnResizeGripPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        EndGripResize(e.Pointer);
    }

    private void OnResizeGripLostMouseCapture(object? sender, PointerCaptureLostEventArgs e)
    {
        _resizeDirection = ResizeDirection.None;
    }

    private void EndGripResize(IPointer pointer)
    {
        if (_resizeDirection == ResizeDirection.None)
        {
            return;
        }

        _resizeDirection = ResizeDirection.None;
        pointer.Capture(null);
    }
}
