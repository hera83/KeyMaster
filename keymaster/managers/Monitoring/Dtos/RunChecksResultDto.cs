namespace keymaster.Managers.Monitoring.Dtos;

/// <summary>Udfaldet af Kør test nu.</summary>
public sealed class RunChecksResultDto
{
    public RunChecksResult Result { get; init; }

    /// <summary>De kontroller, der kørte, med deres resultat.</summary>
    public List<MonitorRunResultDto> Runs { get; init; } = [];

    /// <summary>Kontroller, der blev sprunget over, fordi de allerede kørte.</summary>
    public int BusyCount { get; init; }
}
