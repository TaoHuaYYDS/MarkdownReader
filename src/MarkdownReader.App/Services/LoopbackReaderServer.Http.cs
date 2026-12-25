using System.Net.Sockets;
using System.Text;
using MarkdownReader.App.Common;

namespace MarkdownReader.App.Services;

public sealed partial class LoopbackReaderServer
{
    private const string CspPolicy =
        "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data: https: http:; font-src 'self'; connect-src 'self'; object-src 'none'; frame-src 'none'; base-uri 'none'; form-action 'none'";

    private sealed record RouteResult(
        int StatusCode,
        string? ContentType,
        byte[]? Body,
        string? FilePath,
        bool IsHtml = false,
        string? CacheControl = null)
    {
        public static RouteResult Error(int statusCode, string message)
        {
            return new RouteResult(statusCode, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes(message), null);
        }

        public static RouteResult Bytes(byte[] body, string contentType, string cacheControl, bool isHtml = false)
        {
            return new RouteResult(200, contentType, body, null, isHtml, cacheControl);
        }

        public static RouteResult File(string filePath, string contentType, string cacheControl)
        {
            return new RouteResult(200, contentType, null, filePath, false, cacheControl);
        }
    }

    private sealed record ParsedRequest(string Method, string Target, string Host, int ErrorStatus, string? Error);

    private async Task ProcessConnectionAsync(TcpClient client, CancellationToken serverToken)
    {
        using var stream = client.GetStream();
        var request = await ReadRequestAsync(stream, serverToken).ConfigureAwait(false);
        if (request.Error is not null)
        {
            await WriteResponseAsync(stream, RouteResult.Error(request.ErrorStatus, request.Error), false, serverToken).ConfigureAwait(false);
            return;
        }

        if (request.Method is not ("GET" or "HEAD"))
        {
            await WriteResponseAsync(stream, RouteResult.Error(405, "Method Not Allowed"), false, serverToken).ConfigureAwait(false);
            return;
        }

        if (!string.Equals(request.Host, $"127.0.0.1:{_port}", StringComparison.OrdinalIgnoreCase))
        {
            await WriteResponseAsync(stream, RouteResult.Error(403, "Forbidden"), false, serverToken).ConfigureAwait(false);
            return;
        }

        var queryIndex = request.Target.IndexOf('?');
        var path = queryIndex >= 0 ? request.Target[..queryIndex] : request.Target;
        var query = queryIndex >= 0 ? request.Target[(queryIndex + 1)..] : string.Empty;

        RouteResult result;
        try
        {
            result = Route(path, query);
        }
        catch (Exception ex)
        {
            AppLog.Error("Reader server request routing failed", ex);
            result = RouteResult.Error(500, "Internal Server Error");
        }

        await WriteResponseAsync(stream, result, request.Method == "HEAD", serverToken).ConfigureAwait(false);
    }

    private static async Task<ParsedRequest> ReadRequestAsync(NetworkStream stream, CancellationToken serverToken)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(serverToken);
        timeoutCts.CancelAfter(BaseData.HttpReadTimeoutMs);
        var token = timeoutCts.Token;

        try
        {
            using var reader = new StreamReader(stream, Encoding.ASCII, detectEncodingFromByteOrderMarks: false, bufferSize: 1024, leaveOpen: true);
            var requestLine = await reader.ReadLineAsync(token).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(requestLine) || requestLine.Length > BaseData.MaxHeaderBytes)
            {
                return Invalid(400, "Bad Request");
            }

            var total = requestLine.Length;
            string? host = null;
            for (var i = 0; i < 64; i++)
            {
                var line = await reader.ReadLineAsync(token).ConfigureAwait(false);
                if (line is null)
                {
                    return Invalid(400, "Bad Request");
                }

                total += line.Length + 2;
                if (total > BaseData.MaxHeaderBytes)
                {
                    return Invalid(400, "Request Header Fields Too Large");
                }

                if (line.Length == 0)
                {
                    break;
                }

                var colon = line.IndexOf(':');
                if (colon <= 0)
                {
                    return Invalid(400, "Bad Request");
                }

                var name = line[..colon].Trim();
                if (name.Equals("Host", StringComparison.OrdinalIgnoreCase))
                {
                    host = line[(colon + 1)..].Trim();
                }
            }

            var parts = requestLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 3 || !parts[2].Equals("HTTP/1.1", StringComparison.Ordinal))
            {
                return Invalid(400, "Bad Request");
            }

            if (!parts[1].StartsWith('/'))
            {
                return Invalid(400, "Bad Request");
            }

            if (string.IsNullOrEmpty(host))
            {
                return Invalid(400, "Bad Request");
            }

            return new ParsedRequest(parts[0], parts[1], host, 0, null);
        }
        catch (OperationCanceledException)
        {
            return Invalid(400, "Request Timeout");
        }
        catch (IOException ex)
        {
            AppLog.Debug($"Reader server failed to read request: {ex.Message}");
            return Invalid(400, "Bad Request");
        }
    }

    private static ParsedRequest Invalid(int status, string message) => new(string.Empty, string.Empty, string.Empty, status, message);

    private static async Task WriteResponseAsync(NetworkStream stream, RouteResult result, bool headOnly, CancellationToken serverToken)
    {
        var body = result.Body;
        long contentLength;
        if (body is not null)
        {
            contentLength = body.LongLength;
        }
        else if (result.FilePath is not null)
        {
            contentLength = new FileInfo(result.FilePath).Length;
        }
        else
        {
            contentLength = 0;
        }

        var headers = new StringBuilder(512);
        headers.Append("HTTP/1.1 ").Append(result.StatusCode).Append(' ').Append(ReasonPhrase(result.StatusCode)).Append("\r\n");
        headers.Append("Connection: close\r\n");
        headers.Append("Content-Length: ").Append(contentLength).Append("\r\n");
        if (!string.IsNullOrEmpty(result.ContentType))
        {
            headers.Append("Content-Type: ").Append(result.ContentType).Append("\r\n");
        }

        headers.Append("X-Content-Type-Options: nosniff\r\n");
        headers.Append("Referrer-Policy: no-referrer\r\n");
        headers.Append("Cache-Control: ").Append(result.CacheControl ?? (result.IsHtml ? "no-store" : "no-cache")).Append("\r\n");
        if (result.IsHtml)
        {
            headers.Append("Content-Security-Policy: ").Append(CspPolicy).Append("\r\n");
            headers.Append("X-Frame-Options: DENY\r\n");
        }

        if (result.StatusCode == 405)
        {
            headers.Append("Allow: GET, HEAD\r\n");
        }

        headers.Append("\r\n");

        using var writeCts = CancellationTokenSource.CreateLinkedTokenSource(serverToken);
        writeCts.CancelAfter(BaseData.HttpWriteTimeoutMs);
        var token = writeCts.Token;

        await stream.WriteAsync(Encoding.ASCII.GetBytes(headers.ToString()), token).ConfigureAwait(false);
        if (headOnly)
        {
            await stream.FlushAsync(token).ConfigureAwait(false);
            return;
        }

        if (body is not null)
        {
            await stream.WriteAsync(body, token).ConfigureAwait(false);
        }
        else if (result.FilePath is not null)
        {
            await using var file = new FileStream(
                result.FilePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete,
                65536,
                FileOptions.Asynchronous | FileOptions.SequentialScan);
            await file.CopyToAsync(stream, token).ConfigureAwait(false);
        }

        await stream.FlushAsync(token).ConfigureAwait(false);
    }

    private static string ReasonPhrase(int statusCode) => statusCode switch
    {
        200 => "OK",
        400 => "Bad Request",
        403 => "Forbidden",
        404 => "Not Found",
        405 => "Method Not Allowed",
        _ => "Internal Server Error",
    };
}
