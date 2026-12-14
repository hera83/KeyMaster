using keymaster.Data.Models;

namespace keymaster.Repositories.SmtpConfigurations.Dtos;

/// <summary>SMTP-forbindelsen. Adgangskoden er aldrig med, kun id'et på den i secret store.</summary>
public class SmtpConfigurationDto
{
    public Guid Id { get; set; }
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; }
    public SmtpSecurity Security { get; set; }
    public string? UserName { get; set; }
    public Guid? PasswordSecretId { get; set; }
    public string SenderAddress { get; set; } = string.Empty;
    public string? SenderName { get; set; }
    public Guid ConcurrencyStamp { get; set; }
    public DateTime UpdatedAt { get; set; }

    /// <summary>Vært og afsender er udfyldt, så der kan sendes mails.</summary>
    public bool IsConfigured => !string.IsNullOrWhiteSpace(Host) && !string.IsNullOrWhiteSpace(SenderAddress);
}
