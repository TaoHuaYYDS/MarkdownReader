using Avalonia;

namespace MarkdownReader.App.ViewModels;

public sealed class OutlineItemViewModel : ViewModelBase
{
    private bool _isActive;

    public OutlineItemViewModel(string id, int level, string text)
    {
        Id = id;
        Level = Math.Clamp(level, 1, 6);
        Text = text;
    }

    public string Id { get; }

    public int Level { get; }

    public string Text { get; }

    public Thickness RowPadding => new((Level - 1) * 12 + 10, 0, 8, 0);

    public bool IsActive
    {
        get => _isActive;
        set => SetProperty(ref _isActive, value);
    }
}
