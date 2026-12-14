using keymaster.Data.Models;

namespace keymaster.Managers.Incidents.Dtos;

/// <summary>Det, overvågningen siger om én hændelsestype på én service (eller for KeyMaster selv), før tilstandsmaskinen kører.</summary>
public class IncidentCandidate
{
    public AlarmEventType EventType { get; set; }
    public Guid? ServiceId { get; set; }
    public string? ServiceName { get; set; }
    public ServiceEnvironment? Environment { get; set; }
    public string DedupKey { get; set; } = string.Empty;

    /// <summary>Det, der udløste hændelsen, når det skal huskes (MCP-kataloget: snapshottets id).</summary>
    public string? SourceRef { get; set; }

    public List<EndpointSignal> Signals { get; set; } = [];
}
