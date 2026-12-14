namespace keymaster.Managers.Alarms.Dtos;

public enum AlarmActionResult
{
    Success,
    NotFound,
    /// <summary>Der findes allerede en regel for typen og scopet.</summary>
    Duplicate,
    /// <summary>Reglen er ændret af en anden, siden formularen blev hentet.</summary>
    Concurrency,
    /// <summary>Standardreglen for alle services kan ikke slettes.</summary>
    Protected,
    /// <summary>Indtastningen er ikke gyldig. Feltet og beskeden står i resultatet.</summary>
    Invalid,
    /// <summary>Vedligeholdelsesvinduet er allerede slut.</summary>
    AlreadyEnded
}
