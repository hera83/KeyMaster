using System.Net;

namespace keymaster.Infrastructure.Outbound;

/// <summary>Resultatet af OutboundPolicy: tilladt (med de adresser, der må forbindes til), blokeret eller ikke slået op.</summary>
public sealed class OutboundDecision
{
    private OutboundDecision(OutboundDecisionKind kind, string reason, IReadOnlyList<IPAddress> addresses)
    {
        Kind = kind;
        Reason = reason;
        Addresses = addresses;
    }

    public OutboundDecisionKind Kind { get; }

    public bool IsAllowed => Kind == OutboundDecisionKind.Allowed;

    /// <summary>Forklaringen på dansk. Indeholder vært, port og adresser, aldrig stier, query eller secrets.</summary>
    public string Reason { get; }

    /// <summary>De adresser, der må forbindes til. Tom, hvis kaldet ikke er tilladt.</summary>
    public IReadOnlyList<IPAddress> Addresses { get; }

    public static OutboundDecision Allow(IReadOnlyList<IPAddress> addresses, string reason) => new(OutboundDecisionKind.Allowed, reason, addresses);

    public static OutboundDecision Block(string reason) => new(OutboundDecisionKind.Blocked, reason, []);

    public static OutboundDecision Unresolved(string reason) => new(OutboundDecisionKind.Unresolved, reason, []);
}
