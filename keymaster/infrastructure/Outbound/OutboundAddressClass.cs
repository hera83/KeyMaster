namespace keymaster.Infrastructure.Outbound;

/// <summary>Hvordan en IP-adresse behandles af OutboundPolicy.</summary>
public enum OutboundAddressClass
{
    /// <summary>Offentlig adresse: tilladt med https, medmindre Outbound:RequireAllowlistForPublicAddresses er sat.</summary>
    Public,

    /// <summary>Privat net (RFC 1918, CGNAT, IPv6 ULA): kræver en tilladt destination.</summary>
    Private,

    /// <summary>Loopback (127.0.0.0/8, ::1): kræver en tilladt destination.</summary>
    Loopback,

    /// <summary>Link-local, metadata, multicast, 0.0.0.0 og reserverede net: altid blokeret, også med en tilladt destination.</summary>
    Blocked
}
