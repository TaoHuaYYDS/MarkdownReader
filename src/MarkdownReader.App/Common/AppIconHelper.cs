using System.Reflection;
using Avalonia.Controls;
using Avalonia.Platform;

namespace MarkdownReader.App.Common;

public static class AppIconHelper
{
    public static WindowIcon LoadWindowIcon()
    {
        var assemblyName = Assembly.GetExecutingAssembly().GetName().Name ?? "Markdown Reader";
        var candidates = new[]
        {
            new Uri($"avares://{assemblyName}/Assets/AppIcon.ico"),
            new Uri($"avares://{assemblyName.Replace(" ", "%20", StringComparison.Ordinal)}/Assets/AppIcon.ico"),
        };

        foreach (var uri in candidates)
        {
            if (AssetLoader.Exists(uri))
            {
                return new WindowIcon(AssetLoader.Open(uri));
            }
        }

        throw new FileNotFoundException($"Window icon resource not found in assembly {assemblyName}");
    }
}
