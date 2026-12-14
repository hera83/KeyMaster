namespace keymaster.ViewModels.AllowedDestinations;

public class AllowedDestinationListItemViewModel
{
    public Guid Id { get; set; }
    public string Host { get; set; } = string.Empty;
    public string KindText { get; set; } = string.Empty;
    public string PortText { get; set; } = string.Empty;
    public string PurposeText { get; set; } = string.Empty;
    public bool AllowHttp { get; set; }
    public string? Description { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string Summary { get; set; } = string.Empty;
}
