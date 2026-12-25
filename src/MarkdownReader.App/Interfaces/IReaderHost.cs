namespace MarkdownReader.App.Interfaces;

public interface IReaderHost
{
    event EventHandler<string>? RawMessageReceived;
    event EventHandler? PageLoadFailed;
    bool IsAvailable { get; }
    string? WebViewDataDirectory { get; set; }
    Task OpenPageAsync(Uri readerPageUri, CancellationToken cancellationToken = default);
    Task InvokeScriptAsync(string script, CancellationToken cancellationToken = default);
}
