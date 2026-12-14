namespace keymaster.ViewModels.Security;

/// <summary>Systemets tilstand på siden Sikkerhed. Ingen hemmeligheder: nøgle-id'er er hash-præfikser.</summary>
public class SecurityStatusViewModel
{
    public string CurrentKeyId { get; set; } = string.Empty;
    public List<string> PreviousKeyIds { get; set; } = [];
    public List<SecretKeyUsageViewModel> KeyUsage { get; set; } = [];
    public int SecretCount { get; set; }
    public int ReencryptableSecrets { get; set; }
    public int UnknownKeySecrets { get; set; }

    public int ActiveUsers { get; set; }
    public int Administrators { get; set; }
    public int AdministratorsWithMfa { get; set; }
    public int PrivilegedWithoutMfa { get; set; }

    public DateTime? MonitorHeartbeatAt { get; set; }
    public bool MonitorRunning { get; set; }

    public int AllowedDestinations { get; set; }
    public int AllowedDestinationsWithHttp { get; set; }

    public bool RequireMfa { get; set; }
    public bool RequireAllowlistForPublicAddresses { get; set; }
    public int ReauthenticationMinutes { get; set; }
    public int SessionHours { get; set; }
}
