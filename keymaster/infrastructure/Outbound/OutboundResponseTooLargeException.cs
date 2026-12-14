namespace keymaster.Infrastructure.Outbound;

/// <summary>Svaret fra servicen var større end klientens grænse (OutboundClients). Læsningen blev stoppet ved grænsen.</summary>
public class OutboundResponseTooLargeException(string origin, long maxBytes)
    : IOException($"Svaret fra {origin} er større end grænsen på {maxBytes / 1024} KB. KeyMaster stoppede læsningen.")
{
    public string Origin { get; } = origin;

    public long MaxBytes { get; } = maxBytes;
}
