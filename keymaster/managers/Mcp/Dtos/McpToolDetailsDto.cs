using keymaster.Repositories.McpToolTests.Dtos;
using keymaster.Services.McpMonitor.Dtos.Catalog;

namespace keymaster.Managers.Mcp.Dtos;

/// <summary>Inspicér MCP-tool: tool'et fra det seneste katalog, om det kan godkendes, og evt. dets tool-test.</summary>
public class McpToolDetailsDto
{
    /// <summary>Tool'et, eller null, når det ikke findes i kataloget (fx fjernet, mens testen stadig er godkendt).</summary>
    public McpCatalogItemDto? Tool { get; set; }

    public bool HasCatalog { get; set; }

    public DateTime? DiscoveredAt { get; set; }

    /// <summary>Hvorfor tool'et ikke kan godkendes som tool-test, eller null, når det kan.</summary>
    public string? SafetyProblem { get; set; }

    public McpToolTestDto? ToolTest { get; set; }
}
