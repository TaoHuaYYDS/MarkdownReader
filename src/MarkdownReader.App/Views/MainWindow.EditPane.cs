using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using MarkdownReader.App.Models;

namespace MarkdownReader.App.Views;

public partial class MainWindow
{
    private double _editSplitRatio = 0.5;
    private bool _editSplitterDragging;
    private ScrollViewer? _editorScrollViewer;
    private DateTime _ignoreEditorScrollUntilUtc = DateTime.MinValue;

    private void InitializeEditPane()
    {
        _viewModel.SavePromptHandler = ShowSavePromptDialogAsync;
        _viewModel.ScrollEditorToRatioRequested += OnScrollEditorToRatioRequested;
        _viewModel.PropertyChanged += OnEditViewModelPropertyChanged;
        EditorTextBox.Loaded += OnEditorLoaded;
        EditSplitter.Cursor = new Cursor(StandardCursorType.SizeNorthSouth);
        ReaderSplitCanvas.SizeChanged += OnReaderSplitCanvasSizeChanged;
        Closed += (_, _) =>
        {
            _viewModel.PropertyChanged -= OnEditViewModelPropertyChanged;
            _viewModel.ScrollEditorToRatioRequested -= OnScrollEditorToRatioRequested;
            ReaderSplitCanvas.SizeChanged -= OnReaderSplitCanvasSizeChanged;
            if (_editorScrollViewer is not null)
            {
                _editorScrollViewer.ScrollChanged -= OnEditorScrollChanged;
            }
        };

        ApplyEditPaneLayout();
    }

    private void OnReaderSplitCanvasSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        ApplyEditPaneLayout();
    }

    private void ApplyEditPaneLayout()
    {
        var width = ReaderSplitCanvas.Bounds.Width;
        var height = ReaderSplitCanvas.Bounds.Height;

        Canvas.SetLeft(PreviewSlot, 0);
        Canvas.SetTop(PreviewSlot, 0);
        if (width > 0 && height > 0)
        {
            PreviewSlot.Width = width;
        }

        if (_viewModel.IsEditMode && height > 5)
        {
            var totalBody = height - 5;
            var topHeight = Math.Max(1, totalBody * _editSplitRatio);
            var bottomHeight = Math.Max(1, totalBody - topHeight);

            PreviewSlot.Height = topHeight;
            Canvas.SetTop(EditSplitter, topHeight);
            EditSplitter.Width = width;
            EditSplitter.IsVisible = true;

            Canvas.SetLeft(EditorTextBox, 0);
            Canvas.SetTop(EditorTextBox, topHeight + 5);
            if (width > 0)
            {
                EditorTextBox.Width = width;
            }
            EditorTextBox.Height = bottomHeight;
            EditorTextBox.IsVisible = true;
            EnsureEditorScrollViewerHooked();
            if (_editorScrollViewer is null)
            {
                ScheduleEnsureEditorScrollViewer();
            }
        }
        else
        {
            if (height > 0)
            {
                PreviewSlot.Height = height;
            }

            EditSplitter.IsVisible = false;
            EditorTextBox.IsVisible = false;
            EditorTextBox.Height = 0;
        }
    }

    private void OnEditViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ViewModels.MainWindowViewModel.IsEditMode))
        {
            ApplyEditPaneLayout();
            if (_viewModel.IsEditMode)
            {
                ScheduleEnsureEditorScrollViewer();
            }
        }
    }

    private void OnEditorLoaded(object? sender, RoutedEventArgs e)
    {
        EnsureEditorScrollViewerHooked();
        ApplyEditPaneLayout();
    }

    private void ScheduleEnsureEditorScrollViewer()
    {
        Dispatcher.UIThread.Post(EnsureEditorScrollViewerHooked, DispatcherPriority.Loaded);
        Dispatcher.UIThread.Post(EnsureEditorScrollViewerHooked, DispatcherPriority.Background);
    }

    private void EnsureEditorScrollViewerHooked()
    {
        var scrollViewer = EditorTextBox.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault();
        if (ReferenceEquals(scrollViewer, _editorScrollViewer))
        {
            return;
        }

        if (_editorScrollViewer is not null)
        {
            _editorScrollViewer.ScrollChanged -= OnEditorScrollChanged;
        }

        _editorScrollViewer = scrollViewer;
        if (_editorScrollViewer is not null)
        {
            _editorScrollViewer.ScrollChanged += OnEditorScrollChanged;
        }
    }

    private void OnEditSplitterPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Border border || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        _editSplitterDragging = true;
        e.Pointer.Capture(border);
        e.Handled = true;
    }

    private void OnEditSplitterPointerMoved(object? sender, PointerEventArgs e)
    {
        if (!_editSplitterDragging || ReaderSplitCanvas.Bounds.Height <= 5)
        {
            return;
        }

        var localY = e.GetPosition(ReaderSplitCanvas).Y;
        _editSplitRatio = Math.Clamp((localY - 2.5) / (ReaderSplitCanvas.Bounds.Height - 5), 0.2, 0.8);
        ApplyEditPaneLayout();
        e.Handled = true;
    }

    private void OnEditSplitterPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        EndEditSplitter(e.Pointer);
    }

    private void OnEditSplitterCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        _editSplitterDragging = false;
    }

    private void EndEditSplitter(IPointer pointer)
    {
        if (!_editSplitterDragging)
        {
            return;
        }

        _editSplitterDragging = false;
        pointer.Capture(null);
    }

    private void OnEditorScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        if (!_viewModel.IsEditMode || DateTime.UtcNow < _ignoreEditorScrollUntilUtc || _editorScrollViewer is null)
        {
            return;
        }

        Dispatcher.UIThread.Post(() =>
        {
            var scrollViewer = _editorScrollViewer;
            if (scrollViewer is null || !_viewModel.IsEditMode || DateTime.UtcNow < _ignoreEditorScrollUntilUtc)
            {
                return;
            }

            var maxScroll = scrollViewer.Extent.Height - scrollViewer.Viewport.Height;
            var ratio = maxScroll > 0 ? Math.Clamp(scrollViewer.Offset.Y / maxScroll, 0, 1) : 0;
            _viewModel.NotifyEditorScrolledByUser(ratio);
        }, DispatcherPriority.Background);
    }

    private void OnScrollEditorToRatioRequested(object? sender, double ratio)
    {
        _ = ApplyEditorRatioAsync(ratio);
    }

    private async Task ApplyEditorRatioAsync(double ratio)
    {
        for (var attempt = 0; attempt < 6; attempt++)
        {
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Loaded);
            EnsureEditorScrollViewerHooked();
            var scrollViewer = _editorScrollViewer;
            if (!_viewModel.IsEditMode || scrollViewer is null)
            {
                return;
            }

            var maxScroll = Math.Max(0, scrollViewer.Extent.Height - scrollViewer.Viewport.Height);
            if (maxScroll > 0 || ratio <= 0 || attempt == 5)
            {
                var targetY = Math.Clamp(ratio, 0, 1) * maxScroll;
                _ignoreEditorScrollUntilUtc = DateTime.UtcNow.AddMilliseconds(220);
                scrollViewer.SetCurrentValue(ScrollViewer.OffsetProperty, new Vector(scrollViewer.Offset.X, targetY));
                return;
            }

            await Task.Delay(80);
        }
    }

    private async Task<SavePromptResult> ShowSavePromptDialogAsync()
    {
        var dialog = new SaveConfirmWindow();
        await dialog.ShowDialog(this);
        return dialog.Result;
    }

    private async void OnSaveDocumentClick(object? sender, RoutedEventArgs e)
    {
        await _viewModel.SaveCurrentDocumentAsync();
    }
}
