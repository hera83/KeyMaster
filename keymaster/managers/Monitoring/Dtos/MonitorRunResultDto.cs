using keymaster.Data.Models;

namespace keymaster.Managers.Monitoring.Dtos;

/// <summary>Udfaldet af én kørsel af en kontrol.</summary>
public sealed class MonitorRunResultDto
{
    public MonitorRunOutcome Outcome { get; init; }
    public MonitorCheckKind? Kind { get; init; }

    /// <summary>Resultatet, når Outcome er Ran.</summary>
    public MonitorEvaluation? Evaluation { get; init; }
}
