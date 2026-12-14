namespace keymaster.Infrastructure.Secrets;

/// <summary>Formålene (Secret.Purpose) for hemmeligheder i secret store. Et nyt formål tilføjes i det step, der bruger det.</summary>
public static class SecretPurposes
{
    /// <summary>En brugers TOTP-hemmelighed til totrinsbekræftelse (base32).</summary>
    public const string UserTotp = "user.totp";

    /// <summary>En services Master Key til KeyController (ServiceCredential med formålet Master).</summary>
    public const string ServiceMasterKey = "service.master-key";

    /// <summary>En services valgfri overvågningsnøgle til REST- og MCP-checks (ServiceCredential med formålet Monitor).</summary>
    public const string ServiceMonitorKey = "service.monitor-key";

    /// <summary>Adgangskoden til KeyMasters SMTP-server (SmtpConfiguration.PasswordSecretId).</summary>
    public const string SmtpPassword = "smtp.password";
}
