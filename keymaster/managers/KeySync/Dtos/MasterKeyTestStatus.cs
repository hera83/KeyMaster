namespace keymaster.Managers.KeySync.Dtos;

public enum MasterKeyTestStatus
{
    Succeeded,

    /// <summary>KeyController afviste nøglen eller kunne ikke nås. Detaljerne står i Outcome og Message.</summary>
    Failed,

    NotFound,

    /// <summary>Servicen er arkiveret.</summary>
    InvalidStatus,

    /// <summary>Servicen mangler KeyController-URL eller Master Key.</summary>
    NotConfigured
}
