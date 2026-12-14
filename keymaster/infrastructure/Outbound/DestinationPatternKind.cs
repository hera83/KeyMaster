namespace keymaster.Infrastructure.Outbound;

public enum DestinationPatternKind
{
    /// <summary>Et bestemt værtsnavn, fx api.example.com eller localhost.</summary>
    Host,

    /// <summary>Alle underdomæner, fx *.example.com (ikke example.com selv).</summary>
    Wildcard,

    /// <summary>Én IP-adresse.</summary>
    Address,

    /// <summary>Et net i CIDR-notation, fx 192.168.1.0/24.</summary>
    Network
}
