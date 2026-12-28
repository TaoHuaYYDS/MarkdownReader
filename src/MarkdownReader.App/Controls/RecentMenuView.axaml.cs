using Avalonia.Controls;
using Avalonia.Interactivity;
using MarkdownReader.App.Common;
using MarkdownReader.App.ViewModels;

namespace MarkdownReader.App.Controls;

public partial class RecentMenuView : UserControl
{
    public event EventHandler? CloseRequested;

    public RecentMenuView()
    {
        InitializeComponent();
        EmptyText.Text = UiText.RecentEmpty;
        HintText.Text = UiText.RecentOpenHint;
        ClearButton.Content = UiText.RecentClearAll;
    }

    public void Bind(MainWindowViewModel viewModel)
    {
        DataContext = viewModel;
    }

    private async void OnRecentItemClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: RecentItemViewModel item } || DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        if (await viewModel.OpenRecentItemAsync(item))
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnClearRecentClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.ClearRecentHistory();
        }
    }
}
