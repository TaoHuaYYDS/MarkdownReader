using Avalonia.Controls;

namespace MarkdownReader.App.Interfaces;

public interface IFolderPickerService
{
    Task<string?> PickFolderAsync(Window owner);
}
