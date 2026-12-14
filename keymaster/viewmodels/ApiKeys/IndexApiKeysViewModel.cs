using keymaster.Repositories.RemoteKeys.Dtos;

namespace keymaster.ViewModels.ApiKeys;

/// <summary>API-nøgler: alle nøgler på tværs af services, brugeren har adgang til.</summary>
public class IndexApiKeysViewModel
{
    public string? Q { get; set; }
    public Guid? ServiceId { get; set; }
    public Guid? ConsumerId { get; set; }
    public KeyStatus? Status { get; set; }

    /// <summary>Kun nøgler, der udløber inden for så mange dage (sorteret efter udløb).</summary>
    public int? ExpiresWithin { get; set; }

    public List<OptionViewModel> ExpiresWithinOptions { get; set; } = [];
    public List<OptionViewModel> ServiceOptions { get; set; } = [];
    public List<OptionViewModel> ConsumerOptions { get; set; } = [];
    public List<OptionViewModel> StatusOptions { get; set; } = [];
    public List<ApiKeyListItemViewModel> Items { get; set; } = [];
    public List<PendingCreateViewModel> PendingCreates { get; set; } = [];
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public bool CanManage { get; set; }
    public bool HasAnyAccess { get; set; }
    public bool HasFilter => !string.IsNullOrWhiteSpace(Q) || ServiceId is not null || ConsumerId is not null || Status is not null || ExpiresWithin is not null;
}
