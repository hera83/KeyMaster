using System.Diagnostics;
using keymaster.Data.Models;
using keymaster.Extensions;

namespace keymaster.Infrastructure.Outbound;

/// <summary>
/// Tester en adresse med den udgående klient for formålet: om OutboundPolicy tillader den, og om serveren svarer.
/// Sender en GET uden nøgler eller credentials og læser kun statuskoden, aldrig svarets body.
/// </summary>
public class OutboundProbe(OutboundPolicy policy, IHttpClientFactory httpClientFactory)
{
    public async Task<OutboundProbeResult> ProbeAsync(Uri uri, OutboundPurpose purpose, CancellationToken cancellationToken = default)
    {
        var decision = await policy.EvaluateAsync(uri, purpose, cancellationToken);
        if (!decision.IsAllowed)
        {
            return new OutboundProbeResult
            {
                Outcome = decision.Kind == OutboundDecisionKind.Blocked ? OutboundProbeOutcome.Blocked : OutboundProbeOutcome.Failed,
                Message = SecretRedactor.Redact(decision.Reason)
            };
        }

        var addresses = decision.Addresses.Select(x => x.ToString()).ToList();
        if (OutboundClients.All.All(x => x.Purpose != purpose))
        {
            // SMTP har ingen HTTP-klient. Reglerne er kontrolleret, men der sendes ingen GET til en mailserver.
            return new OutboundProbeResult
            {
                Outcome = OutboundProbeOutcome.AllowedNotSent,
                Message = $"{decision.Reason} Der er ikke sendt noget. Test SMTP-forbindelsen med Send testmail under Notifikationer.",
                Addresses = addresses
            };
        }

        using var client = httpClientFactory.CreateClient(OutboundClients.NameFor(purpose));
        var started = Stopwatch.GetTimestamp();
        try
        {
            using var response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            return new OutboundProbeResult
            {
                Outcome = OutboundProbeOutcome.Reached,
                Message = $"Serveren svarede {(int)response.StatusCode} {response.ReasonPhrase}.",
                StatusCode = (int)response.StatusCode,
                DurationMs = (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds,
                Addresses = addresses
            };
        }
        catch (OutboundBlockedException ex)
        {
            return new OutboundProbeResult { Outcome = OutboundProbeOutcome.Blocked, Message = SecretRedactor.Redact(ex.Reason), Addresses = addresses };
        }
        catch (HttpRequestException ex)
        {
            var blocked = ex.InnerException as OutboundBlockedException ?? ex.InnerException?.InnerException as OutboundBlockedException;
            return blocked is not null
                ? new OutboundProbeResult { Outcome = OutboundProbeOutcome.Blocked, Message = SecretRedactor.Redact(blocked.Reason), Addresses = addresses }
                : new OutboundProbeResult
                {
                    Outcome = OutboundProbeOutcome.Failed,
                    Message = SecretRedactor.Redact("Forbindelsen mislykkedes: " + Innermost(ex).Message),
                    Addresses = addresses
                };
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new OutboundProbeResult
            {
                Outcome = OutboundProbeOutcome.Failed,
                Message = $"Serveren svarede ikke inden for {client.Timeout.TotalSeconds:0} sekunder.",
                Addresses = addresses
            };
        }
    }

    private static Exception Innermost(Exception exception)
    {
        while (exception.InnerException is not null)
        {
            exception = exception.InnerException;
        }

        return exception;
    }
}
