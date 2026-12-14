namespace keymaster.Repositories.Incidents.Dtos;

public enum AcknowledgeIncidentResult
{
    Success,
    NotFound,

    /// <summary>Hændelsen er allerede kvitteret eller løst.</summary>
    NotOpen
}
