namespace keymaster.Infrastructure.Outbound;

/// <summary>Resultatet af en test af en adresse. Indeholder aldrig svarets body eller headere.</summary>
public sealed class OutboundProbeResult
{
    public OutboundProbeOutcome Outcome { get; init; }

    /// <summary>Forklaringen på dansk (redigeret med SecretRedactor).</summary>
    public string Message { get; init; } = string.Empty;

    public int? StatusCode { get; init; }

    public long? DurationMs { get; init; }

    /// <summary>De adresser, værten blev slået op til og må kontaktes på.</summary>
    public IReadOnlyList<string> Addresses { get; init; } = [];
}
