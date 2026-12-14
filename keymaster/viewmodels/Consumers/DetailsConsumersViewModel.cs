using keymaster.ViewModels.ApiKeys;

namespace keymaster.ViewModels.Consumers;

/// <summary>Forbrugerens adgang: oplysninger og nøgler på tværs af de services, brugeren har adgang til.</summary>
public class DetailsConsumersViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string TypeText { get; set; } = string.Empty;
    public string? OwnerName { get; set; }
    public string? PrimaryEmail { get; set; }
    public string? SecondaryEmail { get; set; }
    public string? Purpose { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<ApiKeyListItemViewModel> Keys { get; set; } = [];
    public int TotalKeyCount { get; set; }
    public bool CanManage { get; set; }
}
