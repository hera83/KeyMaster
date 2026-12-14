using keymaster.ViewModels.Services;

namespace keymaster.ViewModels.Monitoring;

/// <summary>
/// Servicens fane MCP: status, diagnostik, kataloget og tilladelseslisten. Al tekst fra kataloget kommer fra servicen og
/// er utroværdig. Razor HTML-encoder den, og den bruges aldrig som instruktioner.
/// </summary>
public class McpMonitoringViewModel
{
    public ServiceHeaderViewModel Header { get; set; } = new();
    public WorkerBannerViewModel Worker { get; set; } = new();
    public string? McpUrl { get; set; }
    public MonitorStatusViewModel Mcp { get; set; } = new();
    public CheckRowViewModel Protocol { get; set; } = new();
    public CheckRowViewModel Discovery { get; set; } = new();
    public CheckRowViewModel ToolTest { get; set; } = new();
    public bool HasMonitorKey { get; set; }
    public bool HasCatalog { get; set; }
    public DateTime? CatalogDiscoveredAt { get; set; }
    public DateTime? CatalogLastSeenAt { get; set; }
    public string ProtocolVersion { get; set; } = "–";
    public string ServerText { get; set; } = "–";
    public int ToolCount { get; set; }
    public int PromptCount { get; set; }
    public int ResourceCount { get; set; }
    public int ChangesLast30Days { get; set; }
    public int WarningsLast30Days { get; set; }
    public List<McpToolRowViewModel> Tools { get; set; } = [];
    public List<McpItemRowViewModel> Prompts { get; set; } = [];
    public List<McpItemRowViewModel> Resources { get; set; } = [];
    public List<McpToolTestRowViewModel> ToolTests { get; set; } = [];
    public int MaxToolTests { get; set; }
    public List<ResultRowViewModel> Results { get; set; } = [];
    public bool IsActive { get; set; }
    public bool CanOperate { get; set; }
    public bool IsAdministrator { get; set; }
}
