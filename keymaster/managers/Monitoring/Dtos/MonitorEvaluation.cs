using keymaster.Data.Models;

namespace keymaster.Managers.Monitoring.Dtos;

/// <summary>En status med årsag og en dansk forklaring.</summary>
public sealed record MonitorEvaluation(MonitorStatus Status, MonitorReason Reason, string Message)
{
    /// <summary>Grænsefladen svarede (Online eller Forringet).</summary>
    public bool IsUp => Status is MonitorStatus.Online or MonitorStatus.Degraded;

    /// <summary>Grænsefladen svarede forkert eller slet ikke (tæller som fejl i træk).</summary>
    public bool IsDown => Status is MonitorStatus.Offline or MonitorStatus.Unauthorized or MonitorStatus.NotFound or MonitorStatus.ProtocolError;
}
