namespace keymaster.Infrastructure.Outbound;

/// <summary>
/// Svaret var en omdirigering (3xx), som KeyMaster ikke følger, så nøgler aldrig sendes videre til en anden adresse.
/// Er en <see cref="OutboundBlockedException"/>, så eksisterende håndtering virker uændret.
/// </summary>
public class OutboundRedirectException(string origin, string reason, int statusCode) : OutboundBlockedException(origin, reason)
{
    public int StatusCode { get; } = statusCode;
}
