using MarkdownReader.App.Common;
using MarkdownReader.App.Interfaces;

namespace MarkdownReader.App.ViewModels;

public sealed partial class MainWindowViewModel
{
    private readonly IContextMenuService _contextMenuService;
    private bool _isBackgroundMenuEnabled;
    private bool _isFileMenuEnabled;
    private bool _isFileAssociationCandidateEnabled;

    private enum ShellToggleKind
    {
        Background,
        FileMenu,
        AssociationCandidate,
    }

    public bool IsContextMenuSupported => _contextMenuService.IsSupported;

    public bool IsBackgroundMenuEnabled
    {
        get => _isBackgroundMenuEnabled;
        set => ApplyMenuToggle(ShellToggleKind.Background, value);
    }

    public bool IsFileMenuEnabled
    {
        get => _isFileMenuEnabled;
        set => ApplyMenuToggle(ShellToggleKind.FileMenu, value);
    }

    public bool IsFileAssociationCandidateEnabled
    {
        get => _isFileAssociationCandidateEnabled;
        set => ApplyMenuToggle(ShellToggleKind.AssociationCandidate, value);
    }

    public void RefreshContextMenuStates()
    {
        var supported = _contextMenuService.IsSupported;
        _isBackgroundMenuEnabled = supported && SafeQuery(() => _contextMenuService.IsBackgroundMenuEnabled());
        _isFileMenuEnabled = supported && SafeQuery(() => _contextMenuService.IsFileMenuEnabled());
        _isFileAssociationCandidateEnabled = supported && SafeQuery(() => _contextMenuService.IsFileAssociationCandidateEnabled());
        OnPropertyChanged(nameof(IsContextMenuSupported));
        OnPropertyChanged(nameof(IsBackgroundMenuEnabled));
        OnPropertyChanged(nameof(IsFileMenuEnabled));
        OnPropertyChanged(nameof(IsFileAssociationCandidateEnabled));
    }

    private void ApplyMenuToggle(ShellToggleKind kind, bool enabled)
    {
        if (!_contextMenuService.IsSupported)
        {
            return;
        }

        var current = kind switch
        {
            ShellToggleKind.Background => _isBackgroundMenuEnabled,
            ShellToggleKind.FileMenu => _isFileMenuEnabled,
            _ => _isFileAssociationCandidateEnabled,
        };
        if (current == enabled)
        {
            return;
        }

        try
        {
            switch (kind)
            {
                case ShellToggleKind.Background:
                    _contextMenuService.SetBackgroundMenuEnabled(enabled);
                    break;
                case ShellToggleKind.FileMenu:
                    _contextMenuService.SetFileMenuEnabled(enabled);
                    break;
                default:
                    _contextMenuService.SetFileAssociationCandidateEnabled(enabled);
                    break;
            }

            AppLog.Info($"Shell integration toggle applied: kind={kind}, requested={enabled}");
        }
        catch (Exception ex)
        {
            AppLog.Error($"Shell integration toggle failed: kind={kind}, requested={enabled}", ex);
            ShowNotice(UiText.ContextMenuToggleFailed);
        }

        RefreshContextMenuStates();
    }

    private static bool SafeQuery(Func<bool> query)
    {
        try
        {
            return query();
        }
        catch (Exception ex)
        {
            AppLog.Error("Shell integration state query failed", ex);
            return false;
        }
    }
}
