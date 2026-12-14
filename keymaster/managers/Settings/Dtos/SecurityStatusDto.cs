using keymaster.Repositories.Secrets.Dtos;

namespace keymaster.Managers.Settings.Dtos;

/// <summary>Systemets tilstand på siden Sikkerhed. Indeholder ingen hemmeligheder (nøgle-id'er er hash-præfikser).</summary>
public class SecurityStatusDto
{
    public string CurrentKeyId { get; set; } = string.Empty;
    public List<string> PreviousKeyIds { get; set; } = [];
    public List<SecretKeyUsageDto> KeyUsage { get; set; } = [];

    /// <summary>Hemmeligheder med en tidligere, indlæst nøgle, som kan genkrypteres.</summary>
    public int ReencryptableSecrets { get; set; }

    /// <summary>Hemmeligheder med en nøgle, der ikke er indlæst, og som ikke kan læses.</summary>
    public int UnknownKeySecrets { get; set; }

    public int ActiveUsers { get; set; }
    public int Administrators { get; set; }
    public int AdministratorsWithMfa { get; set; }

    /// <summary>Aktive administratorer og API-administratorer uden totrinsbekræftelse.</summary>
    public int PrivilegedWithoutMfa { get; set; }

    public DateTime? MonitorHeartbeatAt { get; set; }
    public bool MonitorRunning { get; set; }

    public int AllowedDestinations { get; set; }
    public int AllowedDestinationsWithHttp { get; set; }
}
