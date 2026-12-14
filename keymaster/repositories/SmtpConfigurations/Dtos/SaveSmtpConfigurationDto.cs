using keymaster.Data.Models;

namespace keymaster.Repositories.SmtpConfigurations.Dtos;

public class SaveSmtpConfigurationDto
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; }
    public SmtpSecurity Security { get; set; }
    public string? UserName { get; set; }
    public Guid? PasswordSecretId { get; set; }
    public string SenderAddress { get; set; } = string.Empty;
    public string? SenderName { get; set; }
}
