namespace keymaster.Managers.KeySync.Dtos;

/// <summary>Udfaldet af en synkronisering set fra KeyMaster.</summary>
public enum KeySyncStatus
{
    Succeeded,

    /// <summary>KeyController svarede ikke komplet. Kopien er bevaret og markeret forældet.</summary>
    Failed,

    /// <summary>En anden synkronisering af servicen kører allerede (leasen er taget).</summary>
    AlreadyRunning,

    NotFound,

    /// <summary>Servicen er ikke aktiv (kladde, pauset eller arkiveret).</summary>
    InvalidStatus,

    /// <summary>Servicen mangler KeyController-URL eller Master Key.</summary>
    NotConfigured
}
