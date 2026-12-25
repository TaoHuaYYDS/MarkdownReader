using Avalonia;

namespace MarkdownReader.App.ViewModels;

public sealed class FileTreeNodeViewModel : ViewModelBase
{
    private bool _isExpanded;
    private bool _isLoading;
    private bool _isSelected;
    private string? _errorMessage;

    public FileTreeNodeViewModel(string name, string fullPath, bool isDirectory, int depth)
    {
        Name = name;
        FullPath = fullPath;
        IsDirectory = isDirectory;
        Depth = depth;
    }

    public string Name { get; }

    public string FullPath { get; }

    public bool IsDirectory { get; }

    public int Depth { get; }

    public List<FileTreeNodeViewModel> Children { get; } = new();

    public bool IsLoadedChildren { get; set; }

    public string Glyph => !IsDirectory ? string.Empty : IsExpanded ? "▾" : "▸";

    public Thickness Indent => new(Depth * 14 + 4, 0, 4, 0);

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public bool IsExpanded
    {
        get => _isExpanded;
        set
        {
            if (SetProperty(ref _isExpanded, value))
            {
                OnPropertyChanged(nameof(Glyph));
            }
        }
    }

    public bool IsLoading
    {
        get => _isLoading;
        set => SetProperty(ref _isLoading, value);
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        set
        {
            if (SetProperty(ref _errorMessage, value))
            {
                OnPropertyChanged(nameof(HasError));
            }
        }
    }

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);
}
