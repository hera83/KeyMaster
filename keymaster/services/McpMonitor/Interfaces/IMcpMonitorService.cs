using keymaster.Services.McpMonitor.Dtos.Results;

namespace keymaster.Services.McpMonitor.Interfaces;

/// <summary>
/// Kontroller af services' MCP-servere (Streamable HTTP). Bruger kun den udgående klient OutboundClients.Monitor via
/// OutboundStreamingClient, så SSRF-reglerne og grænsen på 1 MB pr. svar altid gælder. Fjerne fejl returneres som et
/// klassificeret resultat og kastes ikke. Tekst fra serveren er utroværdig og redigeres med SecretRedactor.
/// </summary>
public interface IMcpMonitorService
{
    /// <summary>Opretter forbindelsen med protokolforhandling (server/discover eller initialize) og lukker den igen.</summary>
    Task<McpProbeResultDto> ProbeAsync(McpConnection connection, CancellationToken cancellationToken = default);

    /// <summary>Henter hele kataloget: tools og, når serveren annoncerer dem, prompts, resources og resource templates.</summary>
    Task<McpDiscoveryResultDto> DiscoverAsync(McpConnection connection, CancellationToken cancellationToken = default);

    /// <summary>Kalder ét tool. Svarets indhold returneres ikke, kun om det var en fejl, og om den forventede tekst stod i det.</summary>
    Task<McpToolCallResultDto> CallToolAsync(McpConnection connection, McpToolCall call, CancellationToken cancellationToken = default);
}
