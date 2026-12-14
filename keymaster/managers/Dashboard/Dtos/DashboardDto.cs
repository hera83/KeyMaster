using keymaster.Repositories.Incidents.Dtos;
using keymaster.Repositories.RemoteKeys.Dtos;

namespace keymaster.Managers.Dashboard.Dtos;

/// <summary>Dashboardet: nøgletal, services, grafer, alarmer, udløb og mailkøen inden for brugerens adgang og filtrene.</summary>
public class DashboardDto
{
    public DateTime GeneratedAt { get; set; }

    /// <summary>Services med adgang efter filtrene, uden arkiverede.</summary>
    public int ServiceCount { get; set; }

    /// <summary>Services, hvor en grænseflade har en fejl (samlet status Offline, Afvist, Findes ikke eller Protokolfejl).</summary>
    public int FailingServiceCount { get; set; }

    /// <summary>Aktive services, hvor en måling er forældet.</summary>
    public int StaleServiceCount { get; set; }

    /// <summary>Aktive services, hvor kopien af nøglerne er forældet (synkroniseringen fejler).</summary>
    public int KeysStaleServiceCount { get; set; }

    /// <summary>Aktive nøgler. Hver nøgle tælles én gang, også når den bruges til både REST og MCP.</summary>
    public int ActiveKeyCount { get; set; }

    /// <summary>Åbne og kvitterede hændelser.</summary>
    public int ActiveIncidentCount { get; set; }

    /// <summary>Åbne hændelser, der ikke er kvitteret.</summary>
    public int UnacknowledgedIncidentCount { get; set; }

    /// <summary>Aktive nøgler, der udløber inden for <see cref="ExpiryWindowDays"/>.</summary>
    public int ExpiringKeyCount { get; set; }

    public int ExpiryWindowDays { get; set; }

    /// <summary>De services, tabellen viser (de værste først).</summary>
    public List<DashboardServiceDto> Services { get; set; } = [];

    public DashboardChartDto Chart { get; set; } = new();

    /// <summary>De nyeste aktive hændelser (de alvorligste først).</summary>
    public List<IncidentDto> RecentIncidents { get; set; } = [];

    /// <summary>De nøgler, der udløber først inden for vinduet.</summary>
    public List<RemoteKeyListItemDto> UpcomingExpiries { get; set; } = [];

    /// <summary>Mailkøen, kun når <see cref="DashboardQueryDto.IncludeMail"/> er sat.</summary>
    public DashboardMailDto? Mail { get; set; }

    /// <summary>Grupperne i filteret (kun fra services med adgang).</summary>
    public List<string> Groups { get; set; } = [];

    /// <summary>Overvågningen har givet hjerteslag inden for 90 sekunder fra en vilkårlig instans.</summary>
    public bool MonitorAlive { get; set; }

    public DateTime? MonitorLastBeatAt { get; set; }
}
