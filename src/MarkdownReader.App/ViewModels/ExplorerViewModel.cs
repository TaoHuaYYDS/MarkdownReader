using System.Collections.ObjectModel;
using MarkdownReader.App.Common;
using MarkdownReader.Core.Interfaces;
using MarkdownReader.Core.Models;

namespace MarkdownReader.App.ViewModels;

public sealed class ExplorerViewModel : ViewModelBase
{
    private readonly IFileTreeService _fileTreeService;
    private readonly List<FileTreeNodeViewModel> _roots = new();
    private string? _rootMessage;
    private bool _isLoadingRoot;
    private bool _isRefreshing;

    public ExplorerViewModel(IFileTreeService fileTreeService)
    {
        _fileTreeService = fileTreeService;
        _rootMessage = UiText.EmptyNoFolder;
    }

    public ObservableCollection<FileTreeNodeViewModel> VisibleNodes { get; } = new();

    public string? RootPath { get; private set; }

    public bool HasRoot => RootPath is not null;

    public bool IsRootEmpty { get; private set; }

    public string? LastError { get; private set; }

    public string? RootMessage
    {
        get => _rootMessage;
        private set
        {
            if (SetProperty(ref _rootMessage, value))
            {
                OnPropertyChanged(nameof(HasRootMessage));
            }
        }
    }

    public bool HasRootMessage => !string.IsNullOrEmpty(RootMessage);

    public bool IsLoadingRoot
    {
        get => _isLoadingRoot;
        private set => SetProperty(ref _isLoadingRoot, value);
    }

    public async Task<bool> TryLoadRootAsync(string path, CancellationToken cancellationToken = default)
    {
        LastError = null;
        IsLoadingRoot = true;
        try
        {
            var result = await _fileTreeService.GetChildrenAsync(path, cancellationToken);
            if (!string.IsNullOrEmpty(result.ErrorMessage))
            {
                LastError = result.ErrorMessage;
                return false;
            }

            _roots.Clear();
            AddNodes(_roots, result.Items, 0);
            RootPath = path;
            IsRootEmpty = _roots.Count == 0;
            OnPropertyChanged(nameof(IsRootEmpty));
            RootMessage = IsRootEmpty ? UiText.FolderEmpty : null;
            RebuildVisible();
            return true;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            AppLog.Error($"Explorer failed to load folder: {path}", ex);
            LastError = UiText.FolderOpenFailed;
            return false;
        }
        finally
        {
            IsLoadingRoot = false;
        }
    }

    public void SetSelectedPath(string? fullPath)
    {
        foreach (var node in EnumerateAll(_roots))
        {
            node.IsSelected = fullPath is not null && string.Equals(node.FullPath, fullPath, StringComparison.OrdinalIgnoreCase);
        }
    }

    public void Clear()
    {
        _roots.Clear();
        VisibleNodes.Clear();
        RootPath = null;
        LastError = null;
        IsRootEmpty = false;
        OnPropertyChanged(nameof(IsRootEmpty));
        RootMessage = UiText.EmptyNoFolder;
    }

    public async Task<bool> RefreshRootAsync(CancellationToken cancellationToken = default)
    {
        var root = RootPath;
        if (root is null || _isRefreshing)
        {
            return root is not null;
        }

        _isRefreshing = true;
        try
        {
            var expandedPaths = new HashSet<string>(
                EnumerateAll(_roots).Where(node => node.IsDirectory && node.IsExpanded).Select(node => node.FullPath),
                StringComparer.OrdinalIgnoreCase);
            var selectedPath = EnumerateAll(_roots).FirstOrDefault(node => node.IsSelected)?.FullPath;

            AppLog.Info($"Refreshing file tree root: {root} (expandedFolders={expandedPaths.Count})");
            if (!await TryLoadRootAsync(root, cancellationToken))
            {
                return false;
            }

            await RestoreExpandedAsync(_roots, expandedPaths, cancellationToken);
            RebuildVisible();
            SetSelectedPath(selectedPath);
            return true;
        }
        catch (Exception ex)
        {
            AppLog.Error("Explorer refresh failed", ex);
            LastError = UiText.FolderOpenFailed;
            return false;
        }
        finally
        {
            _isRefreshing = false;
        }
    }

    public async Task ToggleFolderAsync(FileTreeNodeViewModel node, CancellationToken cancellationToken = default)
    {
        if (!node.IsDirectory)
        {
            return;
        }

        if (node.IsExpanded)
        {
            node.IsExpanded = false;
            RebuildVisible();
            return;
        }

        if (await LoadChildrenIfNeededAsync(node, cancellationToken))
        {
            node.IsExpanded = true;
            RebuildVisible();
        }
    }

    private async Task<bool> LoadChildrenIfNeededAsync(FileTreeNodeViewModel node, CancellationToken cancellationToken)
    {
        if (node.IsLoadedChildren)
        {
            return true;
        }

        node.IsLoading = true;
        node.ErrorMessage = null;
        try
        {
            var result = await _fileTreeService.GetChildrenAsync(node.FullPath, cancellationToken);
            if (!string.IsNullOrEmpty(result.ErrorMessage))
            {
                node.ErrorMessage = result.ErrorMessage;
                return false;
            }

            node.Children.Clear();
            AddNodes(node.Children, result.Items, node.Depth + 1);
            node.IsLoadedChildren = true;
            return true;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            AppLog.Error($"Explorer failed to expand folder: {node.FullPath}", ex);
            node.ErrorMessage = UiText.FolderOpenFailed;
            return false;
        }
        finally
        {
            node.IsLoading = false;
        }
    }

    private async Task RestoreExpandedAsync(List<FileTreeNodeViewModel> nodes, HashSet<string> expandedPaths, CancellationToken cancellationToken)
    {
        foreach (var node in nodes)
        {
            if (!node.IsDirectory || !expandedPaths.Contains(node.FullPath))
            {
                continue;
            }

            if (await LoadChildrenIfNeededAsync(node, cancellationToken))
            {
                node.IsExpanded = true;
                await RestoreExpandedAsync(node.Children, expandedPaths, cancellationToken);
            }
        }
    }

    private static void AddNodes(List<FileTreeNodeViewModel> target, IReadOnlyList<FileNode> nodes, int depth)
    {
        foreach (var node in nodes)
        {
            target.Add(new FileTreeNodeViewModel(node.Name, node.FullPath, node.IsDirectory, depth));
        }
    }

    private static IEnumerable<FileTreeNodeViewModel> EnumerateAll(IEnumerable<FileTreeNodeViewModel> nodes)
    {
        foreach (var node in nodes)
        {
            yield return node;
            foreach (var child in EnumerateAll(node.Children))
            {
                yield return child;
            }
        }
    }

    private void RebuildVisible()
    {
        VisibleNodes.Clear();
        foreach (var root in _roots)
        {
            VisibleNodes.Add(root);
            if (root.IsDirectory && root.IsExpanded)
            {
                AddVisibleChildren(root);
            }
        }
    }

    private void AddVisibleChildren(FileTreeNodeViewModel node)
    {
        foreach (var child in node.Children)
        {
            VisibleNodes.Add(child);
            if (child.IsDirectory && child.IsExpanded)
            {
                AddVisibleChildren(child);
            }
        }
    }
}
