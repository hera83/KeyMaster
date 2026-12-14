namespace keymaster.Repositories.McpCatalogSnapshots.Dtos;

/// <summary>Et komplet MCP-katalog. CatalogJson er postlisten som kanonisk JSON (utroværdig tekst fra servicen).</summary>
public class McpCatalogSnapshotDto
{
    public Guid Id { get; set; }
    public Guid ServiceId { get; set; }
    public DateTime DiscoveredAt { get; set; }
    public DateTime LastSeenAt { get; set; }
    public int SeenCount { get; set; }
    public string Hash { get; set; } = string.Empty;
    public int ToolCount { get; set; }
    public int PromptCount { get; set; }
    public int ResourceCount { get; set; }
    public string? ProtocolVersion { get; set; }
    public string? ServerName { get; set; }
    public string? ServerVersion { get; set; }
    public string CatalogJson { get; set; } = "[]";
}
