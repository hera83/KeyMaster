using keymaster.Data.Models;

namespace keymaster.Managers.Incidents.Dtos;

/// <summary>Et endpoints tilstand for én hændelsestype med status, årsag og besked fra den kontrol, der afgør den.</summary>
public record EndpointSignal(
    MonitorInterface Interface,
    SignalState State,
    MonitorStatus? Status = null,
    MonitorReason? Reason = null,
    string? Message = null);
