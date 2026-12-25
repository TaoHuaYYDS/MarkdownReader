using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using MarkdownReader.Core.Models;

namespace MarkdownReader.App.Views;

public partial class MainWindow
{
    private bool _applyingPanelLayout;

    private void SubscribePanelLayoutChanges()
    {
        _viewModel.PropertyChanged += OnViewModelPanelLayoutChanged;
        Closed += OnClosedDetachPanelLayout;
        ApplyPanelLayout();
    }

    private void OnClosedDetachPanelLayout(object? sender, EventArgs e)
    {
        Closed -= OnClosedDetachPanelLayout;
        _viewModel.PropertyChanged -= OnViewModelPanelLayoutChanged;
    }

    private void OnViewModelPanelLayoutChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ViewModels.MainWindowViewModel.PanelLayout)
            or nameof(ViewModels.MainWindowViewModel.PanelStackOrder)
            or nameof(ViewModels.MainWindowViewModel.IsExplorerVisible)
            or nameof(ViewModels.MainWindowViewModel.IsOutlineVisible)
            or nameof(ViewModels.MainWindowViewModel.ExplorerWidth)
            or nameof(ViewModels.MainWindowViewModel.OutlineWidth)
            or nameof(ViewModels.MainWindowViewModel.StackedColumnWidth))
        {
            ApplyPanelLayout();
        }
    }

    private void ApplyPanelLayout()
    {
        if (_applyingPanelLayout)
        {
            return;
        }

        _applyingPanelLayout = true;
        try
        {
            var layout = _viewModel.PanelLayout;
            var stacked = layout is PanelLayoutKind.LeftStacked or PanelLayoutKind.RightStacked;
            if (stacked)
            {
                ApplyStackedLayout(layout == PanelLayoutKind.LeftStacked);
            }
            else
            {
                ApplyHorizontalLayout(layout == PanelLayoutKind.LeftOutlineRightExplorer);
            }
        }
        finally
        {
            _applyingPanelLayout = false;
        }
    }

    private void ApplyHorizontalLayout(bool swapped)
    {
        var ew = _viewModel.ExplorerWidth;
        var ow = _viewModel.OutlineWidth;
        var ev = _viewModel.IsExplorerVisible;
        var ov = _viewModel.IsOutlineVisible;

        ContentGrid.RowDefinitions.Clear();
        ContentGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        ContentGrid.ColumnDefinitions.Clear();
        if (swapped)
        {
            AddPixelColumn(ov ? ow : 0);
            AddStarColumn();
            AddPixelColumn(ev ? ew : 0);

            PlacePanel(OutlinePanel, 0, 0, 1, new Thickness(0, 0, 1, 0));
            PlacePanel(ReaderPanel, 1, 0, 1, new Thickness(0));
            PlacePanel(ExplorerPanel, 2, 0, 1, new Thickness(1, 0, 0, 0));
            ExplorerSplitter.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left;
            OutlineSplitter.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right;
        }
        else
        {
            AddPixelColumn(ev ? ew : 0);
            AddStarColumn();
            AddPixelColumn(ov ? ow : 0);

            PlacePanel(ExplorerPanel, 0, 0, 1, new Thickness(0, 0, 1, 0));
            PlacePanel(ReaderPanel, 1, 0, 1, new Thickness(0));
            PlacePanel(OutlinePanel, 2, 0, 1, new Thickness(1, 0, 0, 0));
            ExplorerSplitter.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right;
            OutlineSplitter.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left;
        }
    }

    private void ApplyStackedLayout(bool leftSide)
    {
        var bothVisible = _viewModel.IsExplorerVisible && _viewModel.IsOutlineVisible;
        var anyVisible = _viewModel.IsExplorerVisible || _viewModel.IsOutlineVisible;
        var sideWidth = anyVisible ? _viewModel.StackedColumnWidth : 0;
        var rowSpan = bothVisible ? 1 : 2;
        var explorerRow = _viewModel.PanelStackOrder == PanelStackOrder.ExplorerTop ? 0 : 1;
        var outlineRow = 1 - explorerRow;

        ContentGrid.RowDefinitions.Clear();
        ContentGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        ContentGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        ContentGrid.ColumnDefinitions.Clear();
        if (leftSide)
        {
            AddPixelColumn(sideWidth);
            AddStarColumn();
            PlacePanel(ExplorerPanel, 0, explorerRow, rowSpan, TopBorderFor(explorerRow, bothVisible, true));
            PlacePanel(OutlinePanel, 0, outlineRow, rowSpan, TopBorderFor(outlineRow, bothVisible, true));
            PlacePanel(ReaderPanel, 1, 0, 2, new Thickness(0));
        }
        else
        {
            AddStarColumn();
            AddPixelColumn(sideWidth);
            PlacePanel(ExplorerPanel, 1, explorerRow, rowSpan, TopBorderFor(explorerRow, bothVisible, false));
            PlacePanel(OutlinePanel, 1, outlineRow, rowSpan, TopBorderFor(outlineRow, bothVisible, false));
            PlacePanel(ReaderPanel, 0, 0, 2, new Thickness(0));
        }

        var align = leftSide ? Avalonia.Layout.HorizontalAlignment.Right : Avalonia.Layout.HorizontalAlignment.Left;
        ExplorerSplitter.HorizontalAlignment = align;
        OutlineSplitter.HorizontalAlignment = align;
    }

    private static Thickness TopBorderFor(int row, bool bothVisible, bool leftSide)
    {
        if (leftSide)
        {
            return row == 0 && bothVisible ? new Thickness(0, 0, 1, 1) : new Thickness(0, 0, 1, 0);
        }

        return row == 0 && bothVisible ? new Thickness(1, 0, 0, 1) : new Thickness(1, 0, 0, 0);
    }

    private static void PlacePanel(Control control, int column, int row, int rowSpan, Thickness border)
    {
        Grid.SetColumn(control, column);
        Grid.SetRow(control, row);
        Grid.SetRowSpan(control, rowSpan);
        if (control is Border panelBorder)
        {
            panelBorder.BorderThickness = border;
            panelBorder.Width = double.NaN;
        }
    }

    private void AddPixelColumn(double width)
    {
        ContentGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(width, GridUnitType.Pixel) });
    }

    private void AddStarColumn()
    {
        ContentGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
    }

    private async void OnSettingsClick(object? sender, RoutedEventArgs e)
    {
        var dialog = new SettingsWindow(_viewModel);
        await dialog.ShowDialog(this);
    }
}
