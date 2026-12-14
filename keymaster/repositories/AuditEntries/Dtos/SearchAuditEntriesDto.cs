using keymaster.Data.Models;

namespace keymaster.Repositories.AuditEntries.Dtos;

public class SearchAuditEntriesDto
{
    /// <summary>Delstreng i aktør, objekt, begrundelse eller ændringer.</summary>
    public string? Text { get; set; }

    /// <summary>Handlingens kode (præcis).</summary>
    public string? Action { get; set; }

    public AuditResult? Result { get; set; }
    public Guid? ActorId { get; set; }
    public Guid? ServiceId { get; set; }

    /// <summary>Fra og med (UTC).</summary>
    public DateTime? FromUtc { get; set; }

    /// <summary>Til, men ikke med (UTC).</summary>
    public DateTime? ToUtc { get; set; }

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}
