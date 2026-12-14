using keymaster.ViewModels.Services;

namespace keymaster.ViewModels.ApiKeys;

/// <summary>Servicens side, fanen API-nøgler: servicens fælles nøgler for REST og MCP.</summary>
public class ServiceApiKeysViewModel
{
    public ServiceHeaderViewModel Header { get; set; } = new();
    public List<ApiKeyListItemViewModel> Items { get; set; } = [];
    public List<PendingCreateViewModel> PendingCreates { get; set; } = [];
    public int TotalCount { get; set; }
    public int PageSize { get; set; }
    public int Page { get; set; }
    public DateTime? KeysSyncedAt { get; set; }
    public DateTime? KeysSyncAttemptedAt { get; set; }
    public bool IsStale { get; set; }

    /// <summary>Rollen må ændre nøgler (Administrator eller API-administrator).</summary>
    public bool CanManage { get; set; }

    /// <summary>Hvorfor der ikke kan oprettes nøgler lige nu (fx servicen er pauset), eller null.</summary>
    public string? CreateUnavailableReason { get; set; }

    public bool CanCreate => CanManage && CreateUnavailableReason is null;

    /// <summary>Administrator: kan oprette KeyMasters overvågningsnøgle på servicen.</summary>
    public bool CanCreateMonitorKey { get; set; }

    public bool HasMonitorKey { get; set; }

    /// <summary>Overvågningsnøglen er KeyMasters egen nøgle på servicen (oprettet her), ikke en værdi, der er sat i hånden.</summary>
    public bool MonitorKeyIsSystemKey { get; set; }
}
