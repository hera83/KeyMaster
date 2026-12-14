namespace keymaster.Data.Models;

/// <summary>Ét forsøg på at sende en mail. Beskeden er redigeret med SecretRedactor.</summary>
public class NotificationAttempt : EntityBase
{
    public Guid JobId { get; set; }
    public NotificationJob? Job { get; set; }

    /// <summary>Forsøgets nummer for mailen (1, 2, …), også på tværs af manuelle genforsøg.</summary>
    public int Number { get; set; }

    public DateTime StartedAt { get; set; }
    public int DurationMs { get; set; }
    public NotificationAttemptOutcome Outcome { get; set; }

    /// <summary>"SMTP" i v1.</summary>
    public string Provider { get; set; } = string.Empty;

    public string? ErrorCode { get; set; }
    public int? SmtpStatusCode { get; set; }
    public string? Message { get; set; }

    /// <summary>Brugeren, der sendte mailen manuelt (testmail), eller null (mailkøen).</summary>
    public string? Actor { get; set; }
}
