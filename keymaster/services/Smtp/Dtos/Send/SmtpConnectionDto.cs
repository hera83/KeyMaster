using keymaster.Data.Models;

namespace keymaster.Services.Smtp.Dtos.Send;

/// <summary>
/// Forbindelsen til SMTP-serveren for ét kald. Adgangskoden er internal og kommer aldrig med i ToString, en besked eller en log.
/// </summary>
public sealed class SmtpConnectionDto
{
    public string Host { get; init; } = string.Empty;
    public int Port { get; init; }
    public SmtpSecurity Security { get; init; }
    public string? UserName { get; init; }

    /// <summary>Adgangskoden i klartekst, hentet fra secret store lige før kaldet. Kun SmtpService læser den.</summary>
    internal string? Password { get; init; }

    public string SenderAddress { get; init; } = string.Empty;
    public string? SenderName { get; init; }
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(30);

    public static SmtpConnectionDto Create(
        string host, int port, SmtpSecurity security, string? userName, string? password, string senderAddress, string? senderName, TimeSpan timeout) => new()
    {
        Host = host,
        Port = port,
        Security = security,
        UserName = userName,
        Password = password,
        SenderAddress = senderAddress,
        SenderName = senderName,
        Timeout = timeout
    };

    public override string ToString() => $"{Host}:{Port} ({Security})";
}
