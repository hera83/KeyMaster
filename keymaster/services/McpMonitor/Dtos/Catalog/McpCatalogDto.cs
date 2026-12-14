namespace keymaster.Services.McpMonitor.Dtos.Catalog;

/// <summary>Et komplet katalog fra én MCP-server, sorteret efter slags og navn, så det kan sammenlignes og hashes.</summary>
public sealed class McpCatalogDto
{
    public string? ProtocolVersion { get; init; }

    public string? ServerName { get; init; }

    public string? ServerVersion { get; init; }

    /// <summary>Alle poster sorteret efter Kind og Name (ordinalt).</summary>
    public List<McpCatalogItemDto> Items { get; init; } = [];
}
