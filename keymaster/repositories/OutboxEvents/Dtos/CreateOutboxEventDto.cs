using keymaster.Data.Models;

namespace keymaster.Repositories.OutboxEvents.Dtos;

/// <summary>En nøglehændelse (fornyet eller tilbagekaldt), der skal behandles af notifikationerne.</summary>
public class CreateOutboxEventDto
{
    public OutboxEventType Type { get; set; }
    public Guid ServiceId { get; set; }

    /// <summary>Nøglen (KeyMasters kopi).</summary>
    public Guid RelatedId { get; set; }

    /// <summary>Unik nøgle, fx "key:{id}:KeyRenewed:{revision}". En hændelse med samme nøgle gemmes ikke igen.</summary>
    public string DedupKey { get; set; } = string.Empty;

    public DateTime OccurredAt { get; set; }

    /// <summary>JSON uden hemmeligheder.</summary>
    public string Payload { get; set; } = "{}";
}
