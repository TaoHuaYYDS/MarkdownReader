using Avalonia.Controls;
using Avalonia.Input;

namespace MarkdownReader.App.Views;

public partial class MainWindow
{
    private enum SplitterTarget
    {
        None,
        ExplorerWidth,
        OutlineWidth,
        StackedWidth,
    }

    private SplitterTarget _splitterTarget;
    private double _splitterGrowthSign = 1;
    private double _splitterStartLocalX;
    private double _splitterStartWidth;

    private void InitializePanelSplitterCursors()
    {
        ExplorerSplitter.Cursor = new Cursor(StandardCursorType.SizeWestEast);
        OutlineSplitter.Cursor = new Cursor(StandardCursorType.SizeWestEast);
    }

    private void OnPanelSplitterPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Border border || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        if (!ResolveSplitterDrag(border.Tag as string, out var target, out var sign, out var startWidth))
        {
            return;
        }

        _splitterTarget = target;
        _splitterGrowthSign = sign;
        _splitterStartWidth = startWidth;
        _splitterStartLocalX = e.GetPosition(this).X;
        e.Pointer.Capture(border);
        e.Handled = true;
    }

    private void OnPanelSplitterPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_splitterTarget == SplitterTarget.None)
        {
            return;
        }

        var dx = e.GetPosition(this).X - _splitterStartLocalX;
        var nextWidth = _splitterStartWidth + _splitterGrowthSign * dx;
        switch (_splitterTarget)
        {
            case SplitterTarget.ExplorerWidth:
                _viewModel.SetExplorerWidth(nextWidth);
                break;
            case SplitterTarget.OutlineWidth:
                _viewModel.SetOutlineWidth(nextWidth);
                break;
            case SplitterTarget.StackedWidth:
                _viewModel.SetStackedColumnWidth(nextWidth);
                break;
        }

        e.Handled = true;
    }

    private void OnPanelSplitterPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        EndPanelSplitter(e.Pointer);
    }

    private void OnPanelSplitterCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        _splitterTarget = SplitterTarget.None;
    }

    private bool ResolveSplitterDrag(string? tag, out SplitterTarget target, out double sign, out double startWidth)
    {
        target = SplitterTarget.None;
        sign = 1;
        startWidth = 0;
        if (string.IsNullOrEmpty(tag))
        {
            return false;
        }

        if (_viewModel.IsStackedLayout)
        {
            target = SplitterTarget.StackedWidth;
            sign = _viewModel.IsLeftStacked ? 1 : -1;
            startWidth = _viewModel.StackedColumnWidth;
            return true;
        }

        if (tag == "Explorer")
        {
            target = SplitterTarget.ExplorerWidth;
            sign = _viewModel.IsLeftExplorerRightOutline ? 1 : -1;
            startWidth = _viewModel.ExplorerWidth;
            return true;
        }

        if (tag == "Outline")
        {
            target = SplitterTarget.OutlineWidth;
            sign = _viewModel.IsLeftOutlineRightExplorer ? 1 : -1;
            startWidth = _viewModel.OutlineWidth;
            return true;
        }

        return false;
    }

    private void EndPanelSplitter(IPointer pointer)
    {
        if (_splitterTarget == SplitterTarget.None)
        {
            return;
        }

        _splitterTarget = SplitterTarget.None;
        pointer.Capture(null);
    }
}
