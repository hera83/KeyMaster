using keymaster.Data.Models;

namespace keymaster.Managers.Mail.Dtos;

/// <summary>Nye SMTP-indstillinger. NewPassword er kun sat, når adgangskoden skal skiftes, og gemmes kun i secret store.</summary>
public class SaveSmtpSettingsDto
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; }
    public SmtpSecurity Security { get; set; }
    public string? UserName { get; set; }
    public string? NewPassword { get; set; }
    public bool RemovePassword { get; set; }
    public string SenderAddress { get; set; } = string.Empty;
    public string? SenderName { get; set; }

    public override string ToString() => $"{Host}:{Port} ({Security})";
}
