namespace keymaster.Infrastructure.Outbound;

public enum OutboundDecisionKind
{
    Allowed,
    Blocked,

    /// <summary>Værten kunne ikke slås op i DNS. Det er en forbindelsesfejl og ikke en blokering.</summary>
    Unresolved
}
