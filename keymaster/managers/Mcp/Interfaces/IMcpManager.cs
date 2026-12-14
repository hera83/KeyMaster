using keymaster.Managers.Mcp.Dtos;
using keymaster.Repositories.McpCatalogSnapshots.Dtos;

namespace keymaster.Managers.Mcp.Interfaces;

/// <summary>
/// MCP-kataloget og tilladelseslisten for tool-tests. Målingerne står i MonitoringManager. Adgang (ServiceAccess,
/// Administrator og genbekræftelse) kontrolleres i controlleren.
/// </summary>
public interface IMcpManager
{
    /// <summary>Det seneste katalog med tilladelseslisten, eller null, når servicen ikke findes.</summary>
    Task<McpCatalogOverviewDto?> GetCatalogAsync(Guid serviceId, CancellationToken cancellationToken = default);

    /// <summary>Ét tool fra det seneste katalog eller fra tilladelseslisten, eller null, når hverken servicen eller tool'et findes.</summary>
    Task<McpToolDetailsDto?> GetToolAsync(Guid serviceId, string toolName, CancellationToken cancellationToken = default);

    /// <summary>Servicens katalogændringer, nyeste først.</summary>
    Task<List<McpCatalogChangeDto>> GetChangesAsync(Guid serviceId, CancellationToken cancellationToken = default);

    /// <summary>Godkender et read-only tool som tool-test (eller erstatter godkendelsen) og skriver i revisionsloggen.</summary>
    Task<ToolTestResultDto> ApproveToolTestAsync(Guid serviceId, ApproveToolTestDto dto, CancellationToken cancellationToken = default);

    /// <summary>Fjerner en tool-test fra tilladelseslisten og skriver i revisionsloggen.</summary>
    Task<ToolTestResult> RemoveToolTestAsync(Guid serviceId, string toolName, CancellationToken cancellationToken = default);
}
