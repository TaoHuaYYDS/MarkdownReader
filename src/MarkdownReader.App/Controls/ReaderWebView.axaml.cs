using Avalonia.Controls;
using Avalonia.Platform;
using Avalonia.Threading;
using MarkdownReader.App.Common;
using MarkdownReader.App.Interfaces;

namespace MarkdownReader.App.Controls;

public partial class ReaderWebView : UserControl, IReaderHost
{
    private NativeWebView? _webView;
    private Uri? _allowedBaseUri;

    public ReaderWebView()
    {
        InitializeComponent();
    }

    public event EventHandler<string>? RawMessageReceived;

    public event EventHandler? PageLoadFailed;

    public bool IsAvailable => true;

    public string? WebViewDataDirectory { get; set; }

    public async Task OpenPageAsync(Uri readerPageUri, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _allowedBaseUri = new Uri(readerPageUri, ".");
        var webView = EnsureWebView();
        AppLog.Info($"Reader WebView navigation to reader page requested: {readerPageUri}");

        for (var i = 0; i < 40 && (Bounds.Width <= 0 || Bounds.Height <= 0); i++)
        {
            await Task.Delay(25, cancellationToken);
        }

        await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Loaded);
        webView.Source = readerPageUri;
    }

    public Task InvokeScriptAsync(string script, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var webView = _webView ?? throw new InvalidOperationException("Reader WebView has not been created.");
        return webView.InvokeScript(script);
    }

    public void Release()
    {
        _allowedBaseUri = null;
        var webView = _webView;
        if (webView is null)
        {
            return;
        }

        webView.EnvironmentRequested -= OnEnvironmentRequested;
        webView.NavigationStarted -= OnNavigationStarted;
        webView.NavigationCompleted -= OnNavigationCompleted;
        webView.WebMessageReceived -= OnWebMessageReceived;
        webView.NewWindowRequested -= OnNewWindowRequested;
        webView.ProcessTerminated -= OnProcessTerminated;
        Content = null;
        _webView = null;
        AppLog.Info("Reader WebView released");
    }

    private NativeWebView EnsureWebView()
    {
        if (_webView is not null)
        {
            return _webView;
        }

        AppLog.Info("Creating NativeWebView (lazy)");
        var webView = new NativeWebView();
        webView.EnvironmentRequested += OnEnvironmentRequested;
        webView.NavigationStarted += OnNavigationStarted;
        webView.NavigationCompleted += OnNavigationCompleted;
        webView.WebMessageReceived += OnWebMessageReceived;
        webView.NewWindowRequested += OnNewWindowRequested;
        webView.ProcessTerminated += OnProcessTerminated;
        _webView = webView;
        Content = webView;
        return webView;
    }

    private void OnEnvironmentRequested(object? sender, WebViewEnvironmentRequestedEventArgs e)
    {
        AppLog.Info($"Configuring WebView environment: args={e.GetType().Name}, devTools=false, dataDirectory={(string.IsNullOrWhiteSpace(WebViewDataDirectory) ? "(default)" : WebViewDataDirectory)}");
        e.EnableDevTools = false;
        var dataDirectory = WebViewDataDirectory;

        if (e is WindowsWebView2EnvironmentRequestedEventArgs windows && !string.IsNullOrWhiteSpace(dataDirectory))
        {
            windows.UserDataFolder = dataDirectory;
            windows.ProfileName = "MarkdownReader";
        }
        else if (e is LinuxWpeWebViewEnvironmentRequestedEventArgs wpe && !string.IsNullOrWhiteSpace(dataDirectory))
        {
            wpe.DataDirectory = dataDirectory;
            wpe.CacheDirectory = Path.Combine(dataDirectory, "cache");
        }
        else if (e is AppleWKWebViewEnvironmentRequestedEventArgs apple)
        {
            apple.NonPersistentDataStore = true;
        }
    }

    private void OnNavigationStarted(object? sender, WebViewNavigationStartingEventArgs e)
    {
        if (e.Request is null)
        {
            return;
        }

        if (_allowedBaseUri is not null
            && e.Request.AbsoluteUri.StartsWith(_allowedBaseUri.AbsoluteUri, StringComparison.Ordinal))
        {
            return;
        }

        AppLog.Info($"Reader WebView blocked navigation outside reader origin: scheme={e.Request.Scheme}, host={e.Request.Host}");
        e.Cancel = true;
    }

    private void OnNavigationCompleted(object? sender, WebViewNavigationCompletedEventArgs e)
    {
        if (!e.IsSuccess)
        {
            AppLog.Error("Reader WebView navigation completed with failure");
            PageLoadFailed?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            AppLog.Info("Reader WebView navigation completed");
        }
    }

    private void OnWebMessageReceived(object? sender, WebMessageReceivedEventArgs e)
    {
        if (!string.IsNullOrEmpty(e.Body))
        {
            RawMessageReceived?.Invoke(this, e.Body);
        }
    }

    private void OnNewWindowRequested(object? sender, WebViewNewWindowRequestedEventArgs e)
    {
        e.Handled = true;
    }

    private void OnProcessTerminated(object? sender, WebViewProcessTerminatedEventArgs e)
    {
        AppLog.Error($"Reader WebView process terminated: {e.Reason ?? "no reason"}");
        PageLoadFailed?.Invoke(this, EventArgs.Empty);
    }
}
