using keymaster.Data.Models;

namespace keymaster.Managers.Mail.Dtos;

/// <summary>SMTP-indstillingerne til visning. Adgangskoden er aldrig med, kun om der er en.</summary>
public class SmtpSettingsDto
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public SmtpSecurity Security { get; set; } = SmtpSecurity.StartTls;
    public string? UserName { get; set; }
    public bool HasPassword { get; set; }
    public string SenderAddress { get; set; } = string.Empty;
    public string? SenderName { get; set; }
    public bool IsConfigured { get; set; }

    /// <summary>ConcurrencyStamp, eller null, når SMTP aldrig er gemt.</summary>
    public Guid? ConcurrencyStamp { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
