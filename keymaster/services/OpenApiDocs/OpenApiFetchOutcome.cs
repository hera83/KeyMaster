using System.ComponentModel.DataAnnotations;

namespace keymaster.Services.OpenApiDocs;

/// <summary>Hvordan en hentning af et OpenAPI-dokument endte. Fjerne fejl klassificeres i stedet for at blive kastet.</summary>
public enum OpenApiFetchOutcome
{
    [Display(Name = "Hentet")]
    Fetched,

    /// <summary>Servicen svarede med en anden status end 2xx (statuskoden står i resultatet).</summary>
    [Display(Name = "Fejlstatus")]
    HttpError,

    [Display(Name = "For stort")]
    TooLarge,

    [Display(Name = "Ikke et OpenAPI-dokument")]
    InvalidDocument,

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
    Blocked
}
