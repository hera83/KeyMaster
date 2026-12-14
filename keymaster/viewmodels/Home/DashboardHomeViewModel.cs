using keymaster.Data.Models;
using keymaster.Infrastructure.TagHelpers;

namespace keymaster.ViewModels.Home;

/// <summary>Den del af dashboardet, som hentes igen hvert 30. sekund (partialet _Dashboard).</summary>
public class DashboardHomeViewModel
{
    public DateTime GeneratedAt { get; set; }

    /// <summary>Tidspunktet i KeyMaster:TimeZone, fx "14:03:12". Vises som "Opdateret kl. …".</summary>
    public string GeneratedText { get; set; } = string.Empty;

    /// <summary>Filtrene som query-parametre til links (miljø og gruppe), så listerne viser det samme udsnit.</summary>
    public ServiceEnvironment? Environment { get; set; }
    public string? Group { get; set; }
    public bool HasFilter { get; set; }

    /// <summary>Brugeren har adgang til mindst én service eller et miljø.</summary>
    public bool HasAnyAccess { get; set; }

    public int ServiceCount { get; set; }
    public string ServiceDetail { get; set; } = string.Empty;
    public string ServiceTone { get; set; } = string.Empty;
    public int ActiveKeyCount { get; set; }
    public int ActiveIncidentCount { get; set; }
    public string IncidentDetail { get; set; } = string.Empty;
    public string IncidentTone { get; set; } = string.Empty;
    public int ExpiringKeyCount { get; set; }
    public int ExpiryWindowDays { get; set; }
    public string ExpiryTone { get; set; } = string.Empty;

    /// <summary>Overvågningen har ikke givet hjerteslag inden for 90 sekunder.</summary>
    public bool MonitorDown { get; set; }
    public DateTime? MonitorLastBeatAt { get; set; }

    public string PeriodText { get; set; } = string.Empty;
    public string AvailabilityText { get; set; } = "–";
    public string AvailabilityDetail { get; set; } = string.Empty;
    public LineChart AvailabilityChart { get; set; } = new();
    public string DurationText { get; set; } = "–";
    public string DurationDetail { get; set; } = string.Empty;
    public LineChart DurationChart { get; set; } = new();

    /// <summary>Ingen af grænsefladerne har målinger i perioden.</summary>
    public bool NoMeasurements { get; set; }

    public List<DashboardServiceRowViewModel> Services { get; set; } = [];
    public List<DashboardIncidentViewModel> Incidents { get; set; } = [];
    public List<DashboardExpiryViewModel> Expiries { get; set; } = [];
    public DashboardMailViewModel? Mail { get; set; }
}
