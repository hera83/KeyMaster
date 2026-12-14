using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>Krypteringen af forbindelsen til SMTP-serveren. Gemmes som tekst. Certifikat og værtsnavn valideres altid.</summary>
public enum SmtpSecurity
{
    [Display(Name = "STARTTLS", Description = "Skifter til TLS, før der sendes noget (typisk port 587). Serveren skal understøtte STARTTLS, ellers sendes intet.")]
    StartTls,

    [Display(Name = "SSL/TLS", Description = "Krypteret fra start (typisk port 465).")]
    SslOnConnect,

    [Display(Name = "Ingen (ukrypteret)", Description = "Kun til en relay-server på et lukket net. Kræver en tilladt destination med Tillad http, og der kan ikke logges ind.")]
    None
}
