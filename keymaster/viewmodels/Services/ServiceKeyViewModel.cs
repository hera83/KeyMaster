namespace keymaster.ViewModels.Services;

/// <summary>En af KeyMasters nøgler til servicen. Kun om den er sat og hvornår, aldrig værdien.</summary>
public class ServiceKeyViewModel
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsSet { get; set; }
    public DateTime? SetAt { get; set; }
    public DateTime? RotatedAt { get; set; }
    public DateTime? LastValidatedAt { get; set; }
}
