namespace keymaster.Repositories.NotificationJobs.Dtos;

public enum NotificationJobChangeResult
{
    Success,
    NotFound,

    /// <summary>Mailen er i en tilstand, hvor ændringen ikke er tilladt (fx sendt eller under afsendelse).</summary>
    InvalidState,

    /// <summary>Der findes allerede en mail med samme DedupKey.</summary>
    Duplicate
}
