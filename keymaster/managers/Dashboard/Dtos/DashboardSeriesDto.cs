namespace keymaster.Managers.Dashboard.Dtos;

/// <summary>Én grænseflades tilgængelighed og svartid i perioden.</summary>
public class DashboardSeriesDto
{
    public DashboardInterface Interface { get; set; }
    public List<DashboardPointDto> Points { get; set; } = [];

    /// <summary>Oppe delt med alle svar (Ukendt tæller ikke med). null uden svar.</summary>
    public double? Availability { get; set; }

    /// <summary>Gennemsnitlig svartid for vellykkede målinger. null uden vellykkede målinger.</summary>
    public double? AverageDurationMs { get; set; }

    public int Timeouts { get; set; }

    /// <summary>Andelen af perioderne med mindst ét svar (0-1).</summary>
    public double Coverage { get; set; }

    public int CoveredBuckets { get; set; }
}
