namespace keymaster.ViewModels.ApiKeys;

/// <summary>En nøgle i en tabel (listen, servicens fane og forbrugerens side). Kun preview, aldrig nøglen.</summary>
public class ApiKeyListItemViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string KeyPreview { get; set; } = string.Empty;
    public Guid ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public string EnvironmentText { get; set; } = string.Empty;
    public Guid? ConsumerId { get; set; }
    public string? ConsumerName { get; set; }
    public string? OwnerName { get; set; }
    public string ExpiryText { get; set; } = string.Empty;
    public string? ExpiryTone { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public string StatusTone { get; set; } = "gray";
    public string StatusDescription { get; set; } = string.Empty;
    public bool IsSystemKey { get; set; }
}
