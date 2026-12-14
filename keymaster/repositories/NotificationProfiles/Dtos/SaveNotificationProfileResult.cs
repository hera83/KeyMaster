namespace keymaster.Repositories.NotificationProfiles.Dtos;

public enum SaveNotificationProfileResult
{
    Success,

    /// <summary>Servicen, nøglen eller reglen findes ikke.</summary>
    NotFound,

    /// <summary>Reglen er ændret af en anden siden formularen blev vist.</summary>
    Concurrency
}
