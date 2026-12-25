using MarkdownReader.App.Interfaces;
using MarkdownReader.App.Services;
using MarkdownReader.App.ViewModels;
using MarkdownReader.App.Views;
using MarkdownReader.Core.Interfaces;
using MarkdownReader.Core.Services;
using Microsoft.Extensions.DependencyInjection;

namespace MarkdownReader.App.Common;

public static class ServiceRegistration
{
    public static ServiceCollection CreateServices()
    {
        var services = new ServiceCollection();

        services.AddSingleton<IRuntimePathProvider, RuntimePathProvider>();
        services.AddSingleton<IFileTreeService, FileTreeService>();
        services.AddSingleton<IDocumentService, DocumentService>();
        services.AddSingleton<ISettingsService, SettingsService>();
        services.AddSingleton<IPathResolver, PathResolver>();

        services.AddSingleton<IThemeService, ThemeService>();
        services.AddSingleton<IReaderBridge, WebViewReaderBridge>();
        services.AddSingleton<IReaderAssetServer, LoopbackReaderServer>();
        services.AddSingleton<IFolderPickerService, FolderPickerService>();
        services.AddSingleton<IFilePickerService, FilePickerService>();
        services.AddSingleton<IContextMenuService, WindowsContextMenuService>();
        services.AddSingleton<IPlatformLauncher, PlatformLauncher>();
        services.AddSingleton<IFontCatalogService, FontCatalogService>();

        services.AddSingleton<ExplorerViewModel>();
        services.AddSingleton<OutlineViewModel>();
        services.AddSingleton<TypographyViewModel>();
        services.AddSingleton<MainWindowViewModel>();
        services.AddSingleton<MainWindow>();

        return services;
    }
}
