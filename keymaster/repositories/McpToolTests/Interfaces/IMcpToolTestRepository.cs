using keymaster.Repositories.McpToolTests.Dtos;

namespace keymaster.Repositories.McpToolTests.Interfaces;

public interface IMcpToolTestRepository
{
    /// <summary>Servicens godkendte tool-tests sorteret efter tool-navn.</summary>
    Task<List<McpToolTestDto>> GetByServiceAsync(Guid serviceId, CancellationToken cancellationToken = default);

    Task<McpToolTestDto?> GetAsync(Guid serviceId, string toolName, CancellationToken cancellationToken = default);

    /// <summary>Antal tool-tests, der er slået til, pr. service. Services uden tests er ikke med.</summary>
    Task<Dictionary<Guid, int>> CountEnabledAsync(IReadOnlyCollection<Guid> serviceIds, CancellationToken cancellationToken = default);

    /// <summary>Opretter eller erstatter godkendelsen af et tool. Det seneste resultat nulstilles.</summary>
    Task<McpToolTestDto> SaveAsync(SaveMcpToolTestDto dto, CancellationToken cancellationToken = default);

    /// <summary>True, hvis testen fandtes.</summary>
    Task<bool> DeleteAsync(Guid serviceId, string toolName, CancellationToken cancellationToken = default);

    /// <summary>Gemmer resultatet af en kørsel. False, hvis testen er fjernet i mellemtiden.</summary>
    Task<bool> RecordRunAsync(Guid id, McpToolTestRunDto run, CancellationToken cancellationToken = default);
}
