using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>Årsagen til en kontrols status. Navnet gemmes som tekst, så navnene må ikke ændres.</summary>
public enum MonitorReason
{
    [Display(Name = "Ingen")]
    None,

    [Display(Name = "Langsomt svar")]
    Slow,

    [Display(Name = "Uventet statuskode")]
    UnexpectedStatus,

    [Display(Name = "Serverfejl (5xx)")]
    ServerError,

    [Display(Name = "For mange kald (429)")]
    RateLimited,

    [Display(Name = "Nøglen afvist")]
    Rejected,

    [Display(Name = "Findes ikke (404)")]
    NotFound,

    [Display(Name = "Timeout")]
    Timeout,

    [Display(Name = "Navnet kunne ikke slås op (DNS)")]
    DnsFailure,

    [Display(Name = "Forbindelsen mislykkedes")]
    ConnectionFailed,

    [Display(Name = "TLS-fejl")]
    TlsFailure,

    [Display(Name = "Omdirigering")]
    Redirect,

    [Display(Name = "Blokeret af KeyMaster")]
    Blocked,

    [Display(Name = "Ugyldigt svar")]
    InvalidResponse,

    [Display(Name = "Certifikatet udløber snart")]
    CertificateExpiring,

    [Display(Name = "Certifikatet er udløbet")]
    CertificateExpired,

    [Display(Name = "Nøglen mangler i KeyMaster")]
    MissingCredential,

    [Display(Name = "Kontrollen fejlede i KeyMaster")]
    CheckFailed,

    [Display(Name = "JSON-RPC-fejl")]
    JsonRpcError,

    [Display(Name = "Protokolversionen understøttes ikke")]
    UnsupportedProtocol,

    [Display(Name = "Svaret er for stort")]
    TooLarge,

    [Display(Name = "Tool'et svarede med en fejl")]
    ToolError,

    [Display(Name = "Uventet resultat")]
    UnexpectedResult
}
