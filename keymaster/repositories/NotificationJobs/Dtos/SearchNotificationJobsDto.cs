using keymaster.Data.Models;

namespace keymaster.Repositories.NotificationJobs.Dtos;

public class SearchNotificationJobsDto
{
    /// <summary>Del af modtager, emne eller servicens navn.</summary>
    public string? Text { get; set; }

    /// <summary>Kun disse tilstande. Tom: alle.</summary>
    public List<NotificationJobState> States { get; set; } = [];

    public Guid? ServiceId { get; set; }

    /// <summary>Kun mails om denne nøgle eller hændelse (RelatedId).</summary>
    public Guid? RelatedId { get; set; }

    /// <summary>Kun mails for disse services og mails uden service. Null: alle.</summary>
    public List<Guid>? VisibleServiceIds { get; set; }

    public DateTime? FromUtc { get; set; }
    public DateTime? ToUtc { get; set; }

    /// <summary>True: efter forfaldstid (mailkøen). False: nyeste først (historikken).</summary>
    public bool OrderByDue { get; set; }

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}
