using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using MarkdownReader.App.Common;
using MarkdownReader.App.Interfaces;
using MarkdownReader.Core.Interfaces;
using MarkdownReader.Core.Models;

namespace MarkdownReader.App.Services;

public sealed partial class LoopbackReaderServer : IReaderAssetServer
{
    private readonly IPathResolver _pathResolver;
    private readonly object _sync = new();
    private readonly SemaphoreSlim _connectionLimit = new(BaseData.MaxConcurrentRequests, BaseData.MaxConcurrentRequests);
    private readonly string _assetsRoot;
    private TcpListener? _listener;
    private CancellationTokenSource? _cts;
    private Task? _acceptTask;
    private string _token = string.Empty;
    private int _port;
    private string? _rootPath;
    private DocumentContent? _document;
    private string _docId = string.Empty;
    private long _docSequence;
    private ThemeSnapshot? _themeSnapshot;

    public LoopbackReaderServer(IPathResolver pathResolver)
    {
        _pathResolver = pathResolver;
        _assetsRoot = Path.Combine(AppContext.BaseDirectory, "Assets", BaseData.ReaderDirectoryName);
    }

    public Uri? BaseUri { get; private set; }

    public string? CurrentDocumentId
    {
        get
        {
            lock (_sync)
            {
                return string.IsNullOrEmpty(_docId) ? null : _docId;
            }
        }
    }

    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_listener is not null)
        {
            return Task.CompletedTask;
        }

        var indexPath = Path.Combine(_assetsRoot, BaseData.ReaderIndexFileName);
        if (!File.Exists(indexPath))
        {
            throw new InvalidOperationException(UiText.NoReaderAssets);
        }

        var listener = StartListenerWithFallback();
        try
        {
            _token = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
            _port = ((IPEndPoint)listener.LocalEndpoint).Port;
            _listener = listener;
            _cts = new CancellationTokenSource();
            BaseUri = new Uri($"http://127.0.0.1:{_port}/{_token}/");
            _acceptTask = Task.Run(() => AcceptLoopAsync(listener, _cts.Token), CancellationToken.None);
            AppLog.Info($"Reader server started on loopback port {_port} ({(_port == BaseData.PreferredReaderPort ? "preferred" : "ephemeral fallback")})");
            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            AppLog.Error("Failed to start reader server", ex);
            listener.Stop();
            _listener = null;
            _cts?.Dispose();
            _cts = null;
            BaseUri = null;
            throw;
        }
    }

    private static TcpListener StartListenerWithFallback()
    {
        try
        {
            var preferred = new TcpListener(IPAddress.Loopback, BaseData.PreferredReaderPort);
            preferred.Start();
            return preferred;
        }
        catch (SocketException)
        {
            var fallback = new TcpListener(IPAddress.Loopback, 0);
            fallback.Start();
            return fallback;
        }
    }

    public async Task StopAsync()
    {
        TcpListener? listener;
        CancellationTokenSource? cts;
        Task? acceptTask;

        lock (_sync)
        {
            listener = _listener;
            cts = _cts;
            acceptTask = _acceptTask;
            _listener = null;
            _cts = null;
            _acceptTask = null;
            BaseUri = null;
        }

        if (listener is null)
        {
            cts?.Dispose();
            return;
        }

        try
        {
            cts?.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // Already disposed.
        }

        try
        {
            listener?.Stop();
        }
        catch (SocketException)
        {
            // Already stopped.
        }

        if (acceptTask is not null)
        {
            try
            {
                await acceptTask.WaitAsync(TimeSpan.FromSeconds(2)).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is OperationCanceledException or TimeoutException or AggregateException)
            {
                // Shutdown is best effort.
            }
        }

        AppLog.Info("Reader server stopped");
        cts?.Dispose();
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync().ConfigureAwait(false);
        _connectionLimit.Dispose();
    }

    public void SetRoot(string? rootPath)
    {
        string? normalized = null;
        if (!string.IsNullOrWhiteSpace(rootPath))
        {
            try
            {
                normalized = Path.TrimEndingDirectorySeparator(Path.GetFullPath(rootPath));
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                normalized = null;
            }
        }

        lock (_sync)
        {
            _rootPath = normalized;
            if (normalized is null)
            {
                _document = null;
                _docId = string.Empty;
            }
        }
    }

    public void SetDocument(DocumentContent? document)
    {
        lock (_sync)
        {
            _document = document;
            _docSequence++;
            _docId = document is null ? string.Empty : _docSequence.ToString(CultureInfo.InvariantCulture);
        }
    }

    public void SetTheme(ThemeSnapshot theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        lock (_sync)
        {
            _themeSnapshot = theme;
        }
    }

    private async Task AcceptLoopAsync(TcpListener listener, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            TcpClient client;
            try
            {
                client = await listener.AcceptTcpClientAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (SocketException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (SocketException)
            {
                continue;
            }

            _ = Task.Run(() => HandleConnectionAsync(client, cancellationToken), CancellationToken.None);
        }
    }

    private async Task HandleConnectionAsync(TcpClient client, CancellationToken serverToken)
    {
        var acquired = false;
        try
        {
            await _connectionLimit.WaitAsync(serverToken).ConfigureAwait(false);
            acquired = true;
            using (client)
            {
                await ProcessConnectionAsync(client, serverToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            client.Dispose();
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException)
        {
            client.Dispose();
        }
        catch (Exception ex)
        {
            AppLog.Error("Unhandled reader server connection error", ex);
            client.Dispose();
        }
        finally
        {
            if (acquired)
            {
                _connectionLimit.Release();
            }
        }
    }
}
