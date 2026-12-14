namespace keymaster.Data.Models;

/// <summary>
/// KeyMasters SMTP-forbindelse. Der er højst én række (fast id, se SmtpConfigurationRepository). Adgangskoden ligger i
/// secret store med formålet smtp.password, og her står kun dens id.
/// </summary>
public class SmtpConfiguration : EntityBase
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public SmtpSecurity Security { get; set; } = SmtpSecurity.StartTls;

    /// <summary>Brugernavnet til SMTP AUTH. Null: der logges ikke ind.</summary>
    public string? UserName { get; set; }

    /// <summary>Id'et på adgangskoden i secret store, eller null.</summary>
    public Guid? PasswordSecretId { get; set; }

    public string SenderAddress { get; set; } = string.Empty;
    public string? SenderName { get; set; }

    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();
}
