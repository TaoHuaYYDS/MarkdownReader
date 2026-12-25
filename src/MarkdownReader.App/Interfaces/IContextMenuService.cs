namespace MarkdownReader.App.Interfaces;

public interface IContextMenuService
{
    bool IsSupported { get; }
    bool IsBackgroundMenuEnabled();
    bool IsFileMenuEnabled();
    void SetBackgroundMenuEnabled(bool enabled);
    void SetFileMenuEnabled(bool enabled);
    bool IsFileAssociationCandidateEnabled();
    void SetFileAssociationCandidateEnabled(bool enabled);
}
