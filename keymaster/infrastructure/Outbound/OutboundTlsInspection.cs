using System.Net.Security;

namespace keymaster.Infrastructure.Outbound;

/// <summary>
/// Det, TLS-forhandlingen viste om certifikatet. Errors er None, når certifikatet er gyldigt (kæde, navn og udløb).
/// Indeholder kun offentlige oplysninger fra certifikatet.
/// </summary>
public sealed record OutboundTlsInspection(
    DateTime NotAfterUtc,
    string Subject,
    string Issuer,
    SslPolicyErrors Errors,
    string? Protocol);
