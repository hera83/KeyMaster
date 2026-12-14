namespace keymaster.Data.Models;

/// <summary>
/// En mail i mailkøen til én modtager. Emne og indhold renderes, når mailen lægges i kø, så den sendes præcis som den blev
/// lavet, også hvis skabelonen ændres bagefter. Mailkøen claimer en mail atomisk med en lease (LeaseOwner og LeaseUntil),
/// så den kun sendes fra én instans ad gangen. Indeholder aldrig hemmeligheder.
/// </summary>
public class NotificationJob : EntityBase
{
    public NotificationSource Source { get; set; }
    public EmailTemplateType TemplateType { get; set; }
    public int TemplateVersion { get; set; }

    public string Recipient { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string TextBody { get; set; } = string.Empty;
    public string HtmlBody { get; set; } = string.Empty;

    /// <summary>Servicen, mailen handler om, eller null (KeyMasters egne hændelser og testmails).</summary>
    public Guid? ServiceId { get; set; }
    public Service? Service { get; set; }

    /// <summary>Hændelsen eller nøglen, mailen handler om.</summary>
    public Guid? RelatedId { get; set; }

    /// <summary>Nøglens udløbsrevision, da mailen blev lagt i kø (step 14). Ændres udløbet, sendes mailen ikke.</summary>
    public int? ExpiryRevision { get; set; }

    /// <summary>Unik nøgle, så den samme mail ikke lægges i kø to gange (fx "{outbox-id}:{modtager}"). Null: ingen dedup.</summary>
    public string? DedupKey { get; set; }

    public NotificationJobState State { get; set; } = NotificationJobState.Scheduled;
    public DateTime DueAt { get; set; }

    /// <summary>Hvornår mailen tidligst må sendes (første gang DueAt). Null: venter ikke (sendt, opgivet eller annulleret).</summary>
    public DateTime? NextAttemptAt { get; set; }

    /// <summary>Forsøg siden mailen blev lagt i kø eller sidst blev sendt igen manuelt.</summary>
    public int Attempts { get; set; }
    public int MaxAttempts { get; set; } = 5;

    public string? LeaseOwner { get; set; }
    public DateTime? LeaseUntil { get; set; }

    public string? ErrorCode { get; set; }
    public string? LastError { get; set; }

    /// <summary>Message-ID, som er det samme ved alle forsøg, så modtagerens server kan se dubletter.</summary>
    public string? MessageId { get; set; }
    public DateTime? SentAt { get; set; }

    public List<NotificationAttempt> AttemptLog { get; set; } = [];
}
