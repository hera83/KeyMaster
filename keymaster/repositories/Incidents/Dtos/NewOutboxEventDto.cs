using keymaster.Data.Models;

namespace keymaster.Repositories.Incidents.Dtos;

/// <summary>En ny hændelse til outboxen. DedupKey sættes af repositoriet ud fra hændelsen og typen.</summary>
public class NewOutboxEventDto
{
    public OutboxEventType Type { get; set; }
    public DateTime OccurredAt { get; set; }
    public string Payload { get; set; } = string.Empty;
}
