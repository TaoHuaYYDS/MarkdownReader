using MarkdownReader.Core.Common;
using MarkdownReader.Core.Interfaces;
using MarkdownReader.Core.Models;

namespace MarkdownReader.Core.Services;

public sealed class FileTreeService : IFileTreeService
{
    public Task<FileTreeLoadResult> GetChildrenAsync(string directoryPath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(directoryPath))
        {
            throw new ArgumentException("Directory path is required.", nameof(directoryPath));
        }

        var fullPath = Path.GetFullPath(directoryPath);
        if (!Directory.Exists(fullPath))
        {
            throw new DirectoryNotFoundException($"Directory not found: {fullPath}");
        }

        return Task.Run(() => LoadChildren(fullPath, cancellationToken), cancellationToken);
    }

    private static FileTreeLoadResult LoadChildren(string directoryPath, CancellationToken cancellationToken)
    {
        try
        {
            var options = new EnumerationOptions
            {
                RecurseSubdirectories = false,
                IgnoreInaccessible = false,
                AttributesToSkip = 0,
                ReturnSpecialDirectories = false,
            };

            var nodes = new List<FileNode>();
            foreach (var entry in Directory.EnumerateFileSystemEntries(directoryPath, "*", options))
            {
                cancellationToken.ThrowIfCancellationRequested();

                var name = Path.GetFileName(entry);
                if (string.IsNullOrEmpty(name) || name.StartsWith('.'))
                {
                    continue;
                }

                FileAttributes attributes;
                try
                {
                    attributes = File.GetAttributes(entry);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    continue;
                }

                if (attributes.HasFlag(FileAttributes.Directory))
                {
                    if (BaseData.IgnoredDirectoryNames.Contains(name) || attributes.HasFlag(FileAttributes.ReparsePoint))
                    {
                        continue;
                    }

                    nodes.Add(new FileNode(name, entry, true));
                    continue;
                }

                if (BaseData.ExplorerDocumentExtensions.Contains(Path.GetExtension(name)))
                {
                    nodes.Add(new FileNode(name, entry, false));
                }
            }

            nodes.Sort(CompareNodes);
            return new FileTreeLoadResult(nodes, null);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or System.Security.SecurityException)
        {
            return new FileTreeLoadResult(Array.Empty<FileNode>(), "无法读取此文件夹");
        }
    }

    private static int CompareNodes(FileNode left, FileNode right)
    {
        if (left.IsDirectory != right.IsDirectory)
        {
            return left.IsDirectory ? -1 : 1;
        }

        var byName = NaturalStringComparer.Instance.Compare(left.Name, right.Name);
        return byName != 0
            ? byName
            : StringComparer.OrdinalIgnoreCase.Compare(left.FullPath, right.FullPath);
    }
}
