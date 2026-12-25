using Avalonia.Controls;

namespace MarkdownReader.App.Interfaces;

public interface IFilePickerService
{
    Task<string?> PickMarkdownFileAsync(Window owner);
}
