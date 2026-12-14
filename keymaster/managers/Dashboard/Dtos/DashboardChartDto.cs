namespace keymaster.Managers.Dashboard.Dtos;

/// <summary>Tilgængelighed og svartid i perioden pr. grænseflade, beregnet ud fra aggregaterne.</summary>
public class DashboardChartDto
{
    public DashboardPeriod Period { get; set; }

    /// <summary>Starten af den første periode (UTC).</summary>
    public DateTime First { get; set; }

    /// <summary>Længden af én periode (1 time, 6 timer eller 1 døgn).</summary>
    public TimeSpan Step { get; set; }

    public int BucketCount { get; set; }

    /// <summary>KeyController, REST og MCP i den rækkefølge.</summary>
    public List<DashboardSeriesDto> Series { get; set; } = [];

    /// <summary>Oppe delt med alle svar på tværs af grænsefladerne. null uden målinger.</summary>
    public double? Availability { get; set; }

    /// <summary>Gennemsnitlig svartid for vellykkede målinger på tværs af grænsefladerne. null uden vellykkede målinger.</summary>
    public double? AverageDurationMs { get; set; }

    public int Timeouts { get; set; }

    /// <summary>Andelen af perioderne med mindst ét svar på en af grænsefladerne (0-1).</summary>
    public double Coverage { get; set; }

    /// <summary>Antal perioder med mindst ét svar på en af grænsefladerne.</summary>
    public int CoveredBuckets { get; set; }
}
