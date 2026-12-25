using System.Collections.ObjectModel;
using MarkdownReader.App.Common;
using MarkdownReader.Core.Models.Protocol;

namespace MarkdownReader.App.ViewModels;

public sealed class OutlineViewModel : ViewModelBase
{
    private string _emptyText = UiText.OutlineNoDocumentHint;

    public ObservableCollection<OutlineItemViewModel> Items { get; } = new();

    public bool HasItems => Items.Count > 0;

    public string EmptyText
    {
        get => _emptyText;
        private set => SetProperty(ref _emptyText, value);
    }

    public void SetItems(IReadOnlyList<OutlineItem> items, string? activeId = null)
    {
        Items.Clear();
        foreach (var item in items)
        {
            Items.Add(new OutlineItemViewModel(item.Id, item.Level, item.Text) { IsActive = item.Id == activeId });
        }

        EmptyText = Items.Count == 0 ? UiText.OutlineEmpty : string.Empty;
        OnPropertyChanged(nameof(HasItems));
    }

    public void ResetForNoDocument()
    {
        Items.Clear();
        EmptyText = UiText.OutlineNoDocumentHint;
        OnPropertyChanged(nameof(HasItems));
    }

    public void ResetForLoading()
    {
        Items.Clear();
        EmptyText = UiText.OutlineLoadingHint;
        OnPropertyChanged(nameof(HasItems));
    }

    public void SetActive(string? activeId)
    {
        foreach (var item in Items)
        {
            item.IsActive = item.Id == activeId;
        }
    }
}
