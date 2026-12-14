namespace keymaster.Managers.Notifications.Dtos;

public enum NotificationRuleResult
{
    Success,
    NotFound,

    /// <summary>Ugyldigt input. Feltet og beskeden står i NotificationRuleResultDto.</summary>
    Invalid,

    /// <summary>Reglen er ændret af en anden, siden siden blev åbnet.</summary>
    Concurrency
}
