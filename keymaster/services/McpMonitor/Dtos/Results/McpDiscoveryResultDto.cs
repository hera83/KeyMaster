using keymaster.Services.McpMonitor.Dtos.Catalog;

namespace keymaster.Services.McpMonitor.Dtos.Results;

/// <summary>Kataloget med tools, prompts og resources. Catalog er kun sat, når alle sider blev hentet uden fejl.</summary>
public sealed class McpDiscoveryResultDto : McpResultDto
{
    public McpCatalogDto? Catalog { get; init; }
}
