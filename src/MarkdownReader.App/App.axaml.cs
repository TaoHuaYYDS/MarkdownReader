using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using MarkdownReader.App.Common;
using MarkdownReader.App.Interfaces;
using MarkdownReader.App.Views;
using MarkdownReader.Core.Models;
using Microsoft.Extensions.DependencyInjection;

namespace MarkdownReader.App;

public partial class App : Application
{
    private ServiceProvider? _services;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
        StartupTiming.Mark("App.Initialize XAML loaded");
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            Avalonia.Logging.Logger.Sink = new AvaloniaLogSink();
            AppLog.Info("Application starting");
            try
            {
                _services = ServiceRegistration.CreateServices().BuildServiceProvider();
                StartupTiming.Mark("ServiceProvider built");
                _services.GetRequiredService<IThemeService>().Apply(ThemeKind.Light);
                StartupTiming.Mark("Default theme applied");
                var mainWindow = _services.GetRequiredService<MainWindow>();
                StartupTiming.Mark("MainWindow resolved (DI + ctor)");
            mainWindow.StartupPath = desktop.Args?.FirstOrDefault(a => !string.IsNullOrWhiteSpace(a))?.Trim().Trim('"');
                desktop.MainWindow = mainWindow;
                AppLog.Info("Main window created");
            }
            catch (Exception ex)
            {
                AppLog.Error("Application startup failed", ex);
                throw;
            }
        }

        base.OnFrameworkInitializationCompleted();
    }
}
