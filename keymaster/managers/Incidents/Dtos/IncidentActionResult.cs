namespace keymaster.Managers.Incidents.Dtos;

public enum IncidentActionResult
{
    Success,
    NotFound,
    /// <summary>Kvittering: hændelsen er allerede kvitteret eller løst.</summary>
    NotOpen,
    /// <summary>Kommentaren er tom eller for lang.</summary>
    Invalid
}
