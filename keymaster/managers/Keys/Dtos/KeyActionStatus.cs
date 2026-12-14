namespace keymaster.Managers.Keys.Dtos;

/// <summary>Udfaldet af en handling på en nøgle. Controlleren oversætter det til en besked eller en statusside.</summary>
public enum KeyActionStatus
{
    Succeeded,

    /// <summary>Nøglen, servicen eller forbrugeren findes ikke i KeyMaster.</summary>
    NotFound,

    /// <summary>Servicen er ikke aktiv (kladde, pauset eller arkiveret).</summary>
    InvalidStatus,

    /// <summary>Servicens kontrakt understøtter ikke handlingen, eller KeyMaster kender ikke kontrakten (A10).</summary>
    NotSupported,

    /// <summary>Nøglen findes ikke længere på servicen (fjernet eller tilbagekaldt).</summary>
    Removed,

    /// <summary>En tidligere handling på nøglen har ukendt udfald. Synkronisér servicen først.</summary>
    Pending,

    /// <summary>En synkronisering eller en anden handling på servicen kører lige nu.</summary>
    Busy,

    /// <summary>Servicen mangler KeyController-URL eller Master Key.</summary>
    NotConfigured,

    /// <summary>Nøglen er ændret på servicen, siden siden blev vist. Kopien er opdateret.</summary>
    Conflict,

    /// <summary>Input, KeyMaster afviser (fx en forbruger, der ikke findes).</summary>
    Invalid,

    /// <summary>Servicen afviste handlingen eller kunne ikke nås. Intet er ændret.</summary>
    Failed,

    /// <summary>Servicen svarede ikke på en oprettelse eller rotation. Den kan være udført og gentages aldrig automatisk.</summary>
    UnknownOutcome
}
