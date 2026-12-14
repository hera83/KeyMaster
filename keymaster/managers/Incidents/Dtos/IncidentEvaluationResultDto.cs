namespace keymaster.Managers.Incidents.Dtos;

/// <summary>Resultatet af én evaluering af alarmerne.</summary>
public class IncidentEvaluationResultDto
{
    /// <summary>False, når en anden evaluering havde leasen, så intet blev vurderet.</summary>
    public bool Ran { get; set; }
    public int Opened { get; set; }
    public int Updated { get; set; }
    public int Resolved { get; set; }

    /// <summary>Hændelser, som en samtidig evaluering nåede at gemme først.</summary>
    public int Skipped { get; set; }
}
