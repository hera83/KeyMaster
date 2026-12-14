using keymaster.ViewModels.Services;

namespace keymaster.ViewModels.Monitoring;

/// <summary>Inspicér MCP-tool: tool'ets metadata fra det seneste katalog og formularen til tool-testen.</summary>
public class McpToolMonitoringViewModel
{
    public ServiceHeaderViewModel Header { get; set; } = new();
    public string ToolName { get; set; } = string.Empty;
    public bool InCatalog { get; set; }
    public DateTime? DiscoveredAt { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string InputSchema { get; set; } = "–";
    public string? OutputSchema { get; set; }
    public string ReadOnlyText { get; set; } = "Ikke angivet";
    public string DestructiveText { get; set; } = "Ikke angivet";
    public string IdempotentText { get; set; } = "Ikke angivet";
    public string OpenWorldText { get; set; } = "Ikke angivet";

    /// <summary>Hvorfor tool'et ikke kan godkendes, eller null, når det kan.</summary>
    public string? SafetyProblem { get; set; }
    public McpToolTestRowViewModel? ToolTest { get; set; }
    public ApproveToolTestFormViewModel Form { get; set; } = new();
    public bool IsAdministrator { get; set; }
}
