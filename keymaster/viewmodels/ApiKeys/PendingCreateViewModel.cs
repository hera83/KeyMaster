namespace keymaster.ViewModels.ApiKeys;

/// <summary>En oprettelse med ukendt udfald, der venter på, at servicen synkroniseres.</summary>
public class PendingCreateViewModel
{
    public Guid ServiceId { get; set; }
    public string ServiceText { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DateTime PendingSince { get; set; }
    public string? ConsumerName { get; set; }
}
