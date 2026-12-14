using System.ComponentModel.DataAnnotations;

namespace keymaster.Services.HttpMonitor;

/// <summary>Hvordan et kald i en kontrol endte. Fjerne fejl klassificeres i stedet for at blive kastet.</summary>
public enum HttpProbeOutcome
{
    /// <summary>Servicen svarede (statuskoden står i resultatet). For TLS: forhandlingen gav et certifikat.</summary>
    [Display(Name = "Svarede")]
    Responded,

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
