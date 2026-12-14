namespace keymaster.Managers.Monitoring.Dtos;

public enum RunChecksResult
{
    Success,
    NotFound,

    /// <summary>Servicen er ikke aktiv (kladde, pauset eller arkiveret).</summary>
    NotActive,

    /// <summary>Alle kontroller kører allerede.</summary>
    Busy
}
