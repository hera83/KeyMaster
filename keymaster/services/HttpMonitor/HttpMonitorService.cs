using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Outbound;
using keymaster.Services.HttpMonitor.Dtos.Probes;
using keymaster.Services.HttpMonitor.Interfaces;

namespace keymaster.Services.HttpMonitor;

/// <summary>
/// Kontrollerne af REST og TLS. Alle kald går gennem OutboundClients.Monitor (eller OutboundTlsInspector med samme regler),
/// så tilladte destinationer, DNS-beskyttelse, ingen omdirigeringer og certifikatvalidering altid gælder. Nøglen sendes
/// kun i x-api-key. Alle tekster redigeres med SecretRedactor.
/// </summary>
public class HttpMonitorService(IHttpClientFactory httpClientFactory, OutboundTlsInspector tlsInspector) : IHttpMonitorService
{
    public const string ApiKeyHeader = "x-api-key";

    public async Task<HttpProbeResultDto> GetAsync(HttpProbeRequest request, CancellationToken cancellationToken = default)
    {
        using var client = httpClientFactory.CreateClient(OutboundClients.Monitor);
        var timeout = request.Timeout < client.Timeout ? request.Timeout : client.Timeout;
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(timeout);

        using var message = new HttpRequestMessage(HttpMethod.Get, request.Url);
        message.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("*/*"));
        if (request.HasApiKey)
        {
            message.Headers.Add(ApiKeyHeader, request.ApiKey);
        }

        var started = Stopwatch.GetTimestamp();
        TimeSpan Elapsed() => Stopwatch.GetElapsedTime(started);
        var origin = OutboundUrl.Origin(request.Url);

        try
        {
            using var response = await client.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, timeoutSource.Token);
            return new HttpProbeResultDto
            {
                Outcome = HttpProbeOutcome.Responded,
                StatusCode = (int)response.StatusCode,
                HttpVersion = response.Version.ToString(),
                Duration = Elapsed()
            };
        }
        catch (OutboundRedirectException ex)
        {
            return Fail(HttpProbeOutcome.Redirect, ex.Reason, Elapsed(), ex.StatusCode);
        }
        catch (OutboundBlockedException ex)
        {
            return Fail(HttpProbeOutcome.Blocked, $"KeyMaster blokerede kaldet: {ex.Reason}", Elapsed());
        }
        catch (HttpRequestException ex) when (FindBlocked(ex) is { } blocked)
        {
            return Fail(HttpProbeOutcome.Blocked, $"KeyMaster blokerede kaldet: {blocked.Reason}", Elapsed());
        }
        catch (HttpRequestException ex)
        {
            var (outcome, text) = Classify(ex, origin);
            return Fail(outcome, text, Elapsed());
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Fail(HttpProbeOutcome.Timeout, $"{origin} svarede ikke inden for {timeout.TotalSeconds:0} sekunder.", Elapsed());
        }
    }

    public async Task<TlsProbeResultDto> InspectCertificateAsync(Uri url, TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        var started = Stopwatch.GetTimestamp();
        TimeSpan Elapsed() => Stopwatch.GetElapsedTime(started);
        var origin = OutboundUrl.Origin(url);

        try
        {
            var inspection = await tlsInspector.InspectAsync(url, OutboundPurpose.Monitor, timeout, cancellationToken);
            return new TlsProbeResultDto
            {
                Outcome = HttpProbeOutcome.Responded,
                NotAfterUtc = inspection.NotAfterUtc,
                Subject = SecretRedactor.Redact(inspection.Subject),
                Issuer = SecretRedactor.Redact(inspection.Issuer),
                Errors = inspection.Errors,
                Protocol = inspection.Protocol,
                Duration = Elapsed(),
                Message = inspection.Errors == SslPolicyErrors.None ? string.Empty : DescribeErrors(inspection.Errors)
            };
        }
        catch (OutboundBlockedException ex)
        {
            return FailTls(HttpProbeOutcome.Blocked, $"KeyMaster blokerede kaldet: {ex.Reason}", Elapsed());
        }
        catch (HttpRequestException ex) when (ex.HttpRequestError == HttpRequestError.NameResolutionError)
        {
            return FailTls(HttpProbeOutcome.DnsFailure, SecretRedactor.Redact(ex.Message), Elapsed());
        }
        catch (SocketException ex)
        {
            return FailTls(HttpProbeOutcome.ConnectionFailed, $"Kunne ikke forbinde til {origin}: {SecretRedactor.Redact(ex.Message)}", Elapsed());
        }
        catch (Exception ex) when (ex is AuthenticationException or IOException)
        {
            return FailTls(HttpProbeOutcome.TlsFailure, $"TLS-forhandlingen med {origin} mislykkedes: {SecretRedactor.Redact(ex.Message)}", Elapsed());
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return FailTls(HttpProbeOutcome.Timeout, $"{origin} svarede ikke inden for {timeout.TotalSeconds:0} sekunder.", Elapsed());
        }
    }

    /// <summary>Forklaring af certifikatets fejl på dansk.</summary>
    public static string DescribeErrors(SslPolicyErrors errors)
    {
        var parts = new List<string>();
        if (errors.HasFlag(SslPolicyErrors.RemoteCertificateNotAvailable))
        {
            parts.Add("serveren sendte intet certifikat");
        }
        if (errors.HasFlag(SslPolicyErrors.RemoteCertificateNameMismatch))
        {
            parts.Add("værtens navn passer ikke til certifikatet");
        }
        if (errors.HasFlag(SslPolicyErrors.RemoteCertificateChainErrors))
        {
            parts.Add("certifikatkæden er ikke gyldig (fx selvsigneret, udløbet eller ukendt udsteder)");
        }

        return "Certifikatet er ugyldigt: " + string.Join(", ", parts) + ".";
    }

    private static (HttpProbeOutcome Outcome, string Message) Classify(HttpRequestException exception, string origin)
    {
        var detail = SecretRedactor.Redact(Innermost(exception).Message);
        return exception.HttpRequestError switch
        {
            HttpRequestError.NameResolutionError => (HttpProbeOutcome.DnsFailure, SecretRedactor.Redact(exception.Message)),
            HttpRequestError.SecureConnectionError => (HttpProbeOutcome.TlsFailure, $"TLS-forhandlingen med {origin} mislykkedes: {detail}"),
            _ => (HttpProbeOutcome.ConnectionFailed, $"Kunne ikke forbinde til {origin}: {detail}")
        };
    }

    private static HttpProbeResultDto Fail(HttpProbeOutcome outcome, string message, TimeSpan duration, int? statusCode = null) =>
        new() { Outcome = outcome, Message = SecretRedactor.Redact(message), Duration = duration, StatusCode = statusCode };

    private static TlsProbeResultDto FailTls(HttpProbeOutcome outcome, string message, TimeSpan duration) =>
        new() { Outcome = outcome, Message = SecretRedactor.Redact(message), Duration = duration };

    private static OutboundBlockedException? FindBlocked(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is OutboundBlockedException blocked)
            {
                return blocked;
            }
        }

        return null;
    }

    private static Exception Innermost(Exception exception)
    {
        var current = exception;
        while (current.InnerException is not null)
        {
            current = current.InnerException;
        }

        return current;
    }
}
