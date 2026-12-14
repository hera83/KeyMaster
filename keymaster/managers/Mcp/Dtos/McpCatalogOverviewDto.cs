using keymaster.Repositories.McpCatalogSnapshots.Dtos;
using keymaster.Repositories.McpToolTests.Dtos;
using keymaster.Services.McpMonitor.Dtos.Catalog;

namespace keymaster.Managers.Mcp.Dtos;

/// <summary>Fanen MCP: det seneste komplette katalog, tilladelseslisten og ændringerne de sidste 30 dage.</summary>
public class McpCatalogOverviewDto
{
    /// <summary>Det seneste katalog uden indhold (CatalogJson er tom), eller null, når intet katalog er hentet.</summary>
    public McpCatalogSnapshotDto? Snapshot { get; set; }

    public List<McpCatalogItemDto> Items { get; set; } = [];

    public List<McpToolTestDto> ToolTests { get; set; } = [];

    public int ChangesLast30Days { get; set; }

    public int WarningsLast30Days { get; set; }
}
