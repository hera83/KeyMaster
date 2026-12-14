namespace keymaster.Repositories.AlarmRules.Dtos;

public enum SaveAlarmRuleResult
{
    Success,
    NotFound,

    /// <summary>Der findes allerede en regel for typen og scopet.</summary>
    Duplicate,

    /// <summary>Reglen er ændret af en anden, siden formularen blev hentet.</summary>
    Concurrency,

    /// <summary>Standardreglen for alle services kan ikke slettes.</summary>
    Protected
}
