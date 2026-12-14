using System.Net;
using System.Net.Sockets;
using keymaster.Data.Models;
using keymaster.Repositories.AllowedDestinations.Interfaces;

namespace keymaster.Infrastructure.Outbound;

/// <summary>
/// SSRF-beskyttelsen. Afgør for et udgående kald, om værten må kontaktes, og hvilke IP-adresser der må forbindes til:
/// <list type="bullet">
/// <item>Link-local, metadata, multicast, 0.0.0.0 og reserverede net er altid blokeret.</item>
/// <item>Loopback og private net kræver en tilladt destination.</item>
/// <item>Offentlige adresser er tilladt med https (kræver en tilladt destination, hvis Outbound:RequireAllowlistForPublicAddresses er sat).</item>
/// <item>http kræver en tilladt destination med "Tillad http".</item>
/// </list>
/// Værten slås op ved hvert kald og igen, når forbindelsen åbnes (ConnectCallback), og der forbindes kun til de adresser,
/// der blev kontrolleret. Så kan DNS rebinding ikke sende kaldet til en anden adresse. Destinationerne læses fra databasen
/// ved hvert kald, så en ændring virker med det samme.
/// </summary>
public class OutboundPolicy(
    IServiceScopeFactory scopeFactory,
    IHostResolver resolver,
    OutboundPolicySettings settings,
    ILogger<OutboundPolicy> logger)
{
    public async Task<OutboundDecision> EvaluateAsync(Uri uri, OutboundPurpose purpose, CancellationToken cancellationToken = default)
    {
        var error = OutboundUrl.Validate(uri);
        return error is not null
            ? OutboundDecision.Block(error)
            : await EvaluateAsync(uri.IdnHost, uri.Port, uri.Scheme, purpose, cancellationToken);
    }

    public async Task<OutboundDecision> EvaluateAsync(string host, int port, string scheme, OutboundPurpose purpose, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<IPAddress> addresses;
        try
        {
            addresses = await resolver.ResolveAsync(host, cancellationToken);
        }
        catch (SocketException ex)
        {
            return OutboundDecision.Unresolved($"Værten {DestinationPattern.NormalizeRequestHost(host)} kunne ikke slås op i DNS ({ex.SocketErrorCode}).");
        }

        var rules = await LoadRulesAsync(cancellationToken);
        var decision = Decide(host, port, scheme, purpose, addresses, rules, settings.RequireAllowlistForPublicAddresses);
        if (decision.Kind == OutboundDecisionKind.Blocked)
        {
            logger.LogWarning("Outbound {Purpose} request to {Host}:{Port} blocked: {Reason}", purpose, host, port, decision.Reason);
        }

        return decision;
    }

    /// <summary>Kaldes, når en forbindelse åbnes. Returnerer de adresser, der må forbindes til, eller kaster.</summary>
    public async Task<IReadOnlyList<IPAddress>> AuthorizeConnectionAsync(string host, int port, string scheme, OutboundPurpose purpose, CancellationToken cancellationToken)
    {
        var decision = await EvaluateAsync(host, port, scheme, purpose, cancellationToken);
        return decision.Kind switch
        {
            OutboundDecisionKind.Allowed => decision.Addresses,
            OutboundDecisionKind.Unresolved => throw new HttpRequestException(HttpRequestError.NameResolutionError, decision.Reason),
            _ => throw new OutboundBlockedException($"{scheme}://{DestinationPattern.NormalizeRequestHost(host)}:{port}", decision.Reason)
        };
    }

    /// <summary>Selve reglerne, uden DNS og database. Der forbindes kun til de adresser, der er tilladt.</summary>
    public static OutboundDecision Decide(
        string host,
        int port,
        string scheme,
        OutboundPurpose purpose,
        IReadOnlyList<IPAddress> addresses,
        IReadOnlyList<OutboundRule> rules,
        bool requireAllowlistForPublicAddresses)
    {
        var hostName = DestinationPattern.NormalizeRequestHost(host);
        var isHttp = string.Equals(scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase);
        if (!isHttp && !string.Equals(scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            return OutboundDecision.Block("Kun https og http er tilladt.");
        }

        if (addresses.Count == 0)
        {
            return OutboundDecision.Unresolved($"Værten {hostName} har ingen adresser i DNS.");
        }

        List<IPAddress> allowed = [];
        string? firstDenial = null;
        foreach (var address in addresses)
        {
            var denial = Deny(hostName, port, isHttp, purpose, address, rules, requireAllowlistForPublicAddresses);
            if (denial is null)
            {
                allowed.Add(address);
            }
            else
            {
                firstDenial ??= denial;
            }
        }

        return allowed.Count > 0
            ? OutboundDecision.Allow(allowed, $"{hostName} ({string.Join(", ", allowed)}) må kontaktes på port {port}.")
            : OutboundDecision.Block(firstDenial!);
    }

    private static string? Deny(
        string host,
        int port,
        bool isHttp,
        OutboundPurpose purpose,
        IPAddress address,
        IReadOnlyList<OutboundRule> rules,
        bool requireAllowlistForPublicAddresses)
    {
        var normalized = OutboundAddress.Normalize(address);
        var (addressClass, label) = OutboundAddress.Classify(normalized);
        var target = host == normalized.ToString() ? host : $"{host} ({normalized})";
        if (addressClass == OutboundAddressClass.Blocked)
        {
            return $"{target} er {label} og altid blokeret.";
        }

        var matching = rules.Where(x => x.Covers(host, port, normalized, purpose)).ToList();
        if (addressClass is OutboundAddressClass.Loopback or OutboundAddressClass.Private && matching.Count == 0)
        {
            return $"{target} er {label} og kræver en tilladt destination, der dækker port {port} og formålet.";
        }

        if (addressClass == OutboundAddressClass.Public && requireAllowlistForPublicAddresses && matching.Count == 0)
        {
            return $"{target} er ikke en tilladt destination (Outbound:RequireAllowlistForPublicAddresses er slået til).";
        }

        if (isHttp && !matching.Any(x => x.AllowHttp))
        {
            return $"http til {target} kræver en tilladt destination med Tillad http. Brug https.";
        }

        return null;
    }

    private async Task<IReadOnlyList<OutboundRule>> LoadRulesAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var destinations = await scope.ServiceProvider.GetRequiredService<IAllowedDestinationRepository>().GetAllAsync(cancellationToken);
        List<OutboundRule> rules = [];
        foreach (var destination in destinations)
        {
            if (DestinationPattern.TryParse(destination.Host, out var pattern, out _))
            {
                rules.Add(new OutboundRule(pattern!, destination.Port, destination.Purpose, destination.AllowHttp));
            }
            else
            {
                logger.LogWarning("Allowed destination {DestinationId} has an invalid host and is ignored", destination.Id);
            }
        }

        return rules;
    }
}
