namespace keymaster.Infrastructure.Outbound;

/// <summary>
/// Et udgående kald blev stoppet af OutboundPolicy (SSRF-beskyttelsen) eller fordi svaret var en omdirigering.
/// Beskeden nævner kun skema, vært og port, aldrig sti, query eller secrets.
/// </summary>
public class OutboundBlockedException(string origin, string reason)
    : Exception($"Forbindelsen til {origin} er blokeret: {reason}")
{
    public string Origin { get; } = origin;

    public string Reason { get; } = reason;
}
