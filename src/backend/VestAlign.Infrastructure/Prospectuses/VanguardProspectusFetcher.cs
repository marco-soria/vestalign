using System.Net;
using Microsoft.Extensions.Logging;
using VestAlign.Application.Features.Prospectuses;
using VestAlign.Domain.Catalog;
using VestAlign.Domain.Common;
using VestAlign.Domain.Prospectuses;

namespace VestAlign.Infrastructure.Prospectuses;

/// <summary>
/// Fetches the instrument's summary prospectus (ADR-0007), defence in depth against SSRF: https only, host exactly
/// <see cref="InstrumentAttributes.ProspectusHost"/> on the default port, no redirects followed, every resolved address
/// public (<see cref="PublicAddressConnector"/>), 30 s for the whole fetch, streamed with a 10 MB cap,
/// <c>application/pdf</c> and the <c>%PDF-</c> signature required. The service defaults add the standard resilience
/// handler (retries on transient failures).
/// </summary>
internal sealed partial class VanguardProspectusFetcher(
    HttpClient client, TimeProvider timeProvider, ILogger<VanguardProspectusFetcher> logger) : IProspectusFetcher
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>The primary handler of the typed client: no redirects, no proxy (it would bypass the address check).</summary>
    public static SocketsHttpHandler CreatePrimaryHandler() => new()
    {
        AllowAutoRedirect = false,
        UseProxy = false,
        UseCookies = false,
        ConnectCallback = PublicAddressConnector.ConnectAsync,
        PooledConnectionLifetime = TimeSpan.FromMinutes(5),
    };

    public async Task<Result<byte[]>> FetchAsync(Instrument instrument, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(instrument);
        var result = await FetchUrlAsync(instrument.Attributes.SummaryProspectusUrl, cancellationToken);
        if (result.IsFailure)
        {
            LogFailed(logger, instrument.Ticker.Value, result.Error.Code);
        }

        return result;
    }

    /// <summary>The URL rules apply again here, although the manifest import has checked the URL already.</summary>
    internal async Task<Result<byte[]>> FetchUrlAsync(string url, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps
            || !string.Equals(uri.IdnHost, InstrumentAttributes.ProspectusHost, StringComparison.OrdinalIgnoreCase)
            || !uri.IsDefaultPort
            || uri.UserInfo.Length > 0)
        {
            return ProspectusErrors.HostNotAllowed;
        }

        using var timeout = new CancellationTokenSource(Timeout, timeProvider);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, linked.Token);
            if ((int)response.StatusCode is >= 300 and < 400)
            {
                return ProspectusErrors.RedirectRejected;
            }

            if (!response.IsSuccessStatusCode)
            {
                return ProspectusErrors.SourceUnavailable;
            }

            if (!string.Equals(response.Content.Headers.ContentType?.MediaType, "application/pdf", StringComparison.OrdinalIgnoreCase))
            {
                return ProspectusErrors.NotPdf;
            }

            if (response.Content.Headers.ContentLength > ProspectusErrors.MaxFileBytes)
            {
                return ProspectusErrors.TooLarge;
            }

            await using var body = await response.Content.ReadAsStreamAsync(linked.Token);
            var bytes = await PdfFile.ReadCappedAsync(body, ProspectusErrors.MaxFileBytes, linked.Token);
            return bytes switch
            {
                null => ProspectusErrors.TooLarge,
                _ when !PdfFile.HasSignature(bytes) => ProspectusErrors.NotPdf,
                _ => bytes,
            };
        }
        catch (HttpRequestException exception) when (IsNonPublicAddress(exception))
        {
            return ProspectusErrors.HostNotAllowed;
        }
        catch (HttpRequestException)
        {
            return ProspectusErrors.SourceUnavailable;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Our timeout or the resilience handler's: the caller did not cancel.
            return ProspectusErrors.SourceUnavailable;
        }
        catch (IOException)
        {
            return ProspectusErrors.SourceUnavailable;
        }
    }

    private static bool IsNonPublicAddress(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is NonPublicAddressException)
            {
                return true;
            }
        }

        return false;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Prospectus fetch for {Ticker} failed: {ErrorCode}")]
    private static partial void LogFailed(ILogger logger, string ticker, string errorCode);
}
