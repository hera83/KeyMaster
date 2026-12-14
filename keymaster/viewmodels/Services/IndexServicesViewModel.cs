using keymaster.Data.Models;

namespace keymaster.ViewModels.Services;

public class IndexServicesViewModel
{
    public string? Q { get; set; }
    public ServiceEnvironment? Environment { get; set; }
    public string? Group { get; set; }
    public ServiceStatus? Status { get; set; }
    public string? Owner { get; set; }

    public List<FilterOptionViewModel> EnvironmentOptions { get; set; } = [];
    public List<FilterOptionViewModel> GroupOptions { get; set; } = [];
    public List<FilterOptionViewModel> StatusOptions { get; set; } = [];
    public List<FilterOptionViewModel> OwnerOptions { get; set; } = [];

    public List<ServiceListItemViewModel> Items { get; set; } = [];
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }

    /// <summary>Administrator: kan registrere services.</summary>
    public bool CanManage { get; set; }

    /// <summary>Har brugeren adgang til mindst ét miljø eller én service?</summary>
    public bool HasAnyAccess { get; set; }

    public bool HasFilter =>
        !string.IsNullOrWhiteSpace(Q) || Environment is not null || !string.IsNullOrWhiteSpace(Group) ||
        Status is not null || !string.IsNullOrWhiteSpace(Owner);
}
