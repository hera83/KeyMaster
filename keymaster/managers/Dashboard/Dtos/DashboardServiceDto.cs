using keymaster.Data.Models;
using keymaster.Managers.Monitoring.Dtos;

namespace keymaster.Managers.Dashboard.Dtos;

/// <summary>Én række i dashboardets servicetabel.</summary>
public class DashboardServiceDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ServiceEnvironment Environment { get; set; }
    public string? Group { get; set; }
    public ServiceStatus Status { get; set; }
    public InterfaceStatusDto Interfaces { get; set; } = new();

    /// <summary>Den seneste måling på tværs af servicens kontroller.</summary>
    public DateTime? LastCheckedAt { get; set; }

    /// <summary>Svartiden for den seneste REST health-måling, når den svarede (Online eller Forringet).</summary>
    public long? RestDurationMs { get; set; }

    public int ActiveKeys { get; set; }

    /// <summary>En slået-til kontrol har en måling, der er ældre end 3 × interval + timeout (kun aktive services).</summary>
    public bool MonitoringStale { get; set; }

    /// <summary>Kopien af nøglerne er forældet (synkroniseringen fejler).</summary>
    public bool KeysStale { get; set; }
}
