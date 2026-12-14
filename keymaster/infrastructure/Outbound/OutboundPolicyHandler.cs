using System.Net;
using keymaster.Data.Models;

namespace keymaster.Infrastructure.Outbound;

/// <summary>
/// Første handler i hver udgående HttpClient. Kontrollerer adressen med OutboundPolicy før hvert kald, så en fjernet
/// destination virker med det samme, også på åbne forbindelser. Svar med en omdirigering (3xx) afvises, så nøgler
/// aldrig følger med til en anden adresse.
/// </summary>
public class OutboundPolicyHandler(OutboundPolicy policy, OutboundPurpose purpose) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var uri = request.RequestUri ?? throw new InvalidOperationException("Udgående kald skal have en absolut adresse.");
        var decision = await policy.EvaluateAsync(uri, purpose, cancellationToken);
        if (decision.Kind == OutboundDecisionKind.Unresolved)
        {
            throw new HttpRequestException(HttpRequestError.NameResolutionError, decision.Reason);
        }

        if (!decision.IsAllowed)
        {
            throw new OutboundBlockedException(uri.IsAbsoluteUri ? OutboundUrl.Origin(uri) : uri.ToString(), decision.Reason);
        }

        var response = await base.SendAsync(request, cancellationToken);
        if (IsRedirect(response.StatusCode))
        {
            var location = response.Headers.Location;
            var statusCode = (int)response.StatusCode;
            response.Dispose();
            var target = location is null ? "en ukendt adresse" : OutboundUrl.Describe(location.IsAbsoluteUri ? location : new Uri(uri, location));
            throw new OutboundRedirectException(OutboundUrl.Origin(uri),
                $"Svaret er en omdirigering ({statusCode}) til {target}. KeyMaster følger ikke omdirigeringer, " +
                "så nøgler aldrig sendes videre til en anden adresse. Ret adressen i KeyMaster til den endelige adresse.", statusCode);
        }

        return response;
    }

    private static bool IsRedirect(HttpStatusCode statusCode) =>
        (int)statusCode is >= 300 and < 400 && statusCode != HttpStatusCode.NotModified;
}
