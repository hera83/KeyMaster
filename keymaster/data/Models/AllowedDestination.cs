namespace keymaster.Data.Models;

/// <summary>
/// En administrativt godkendt destination for udgående kald: et værtsnavn (evt. *.domæne), en IP-adresse eller et net (CIDR).
/// Loopback og private net kan kun nås, når en destination tillader dem, og http kræver AllowHttp.
/// </summary>
public class AllowedDestination : EntityBase
{
    /// <summary>Værtsnavn, *.domæne, IP-adresse eller CIDR, normaliseret med små bogstaver.</summary>
    public string Host { get; set; } = string.Empty;

    /// <summary>Kun denne port, eller alle porte (null).</summary>
    public int? Port { get; set; }

    /// <summary>Kun dette formål, eller alle formål (null).</summary>
    public OutboundPurpose? Purpose { get; set; }

    /// <summary>Tillad ukrypteret http til destinationen.</summary>
    public bool AllowHttp { get; set; }

    public string? Description { get; set; }
}
