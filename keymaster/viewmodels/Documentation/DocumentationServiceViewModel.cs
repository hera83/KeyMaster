namespace keymaster.ViewModels.Documentation;

/// <summary>Én række på siden Dokumentation.</summary>
public class DocumentationServiceViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string EnvironmentText { get; set; } = string.Empty;

    /// <summary>Statusteksten, når servicen ikke er aktiv (Kladde eller Pauset), ellers null.</summary>
    public string? StatusText { get; set; }

    public bool HasOpenApiUrl { get; set; }
    public bool HasOpenApiDocument { get; set; }
    public string? OpenApiText { get; set; }
    public DateTime? OpenApiFetchedAt { get; set; }
    public bool OpenApiFailed { get; set; }

    public bool HasMcp { get; set; }
    public string? McpText { get; set; }
    public DateTime? McpSeenAt { get; set; }

    public string ContractText { get; set; } = string.Empty;
    public DateTime? KeysSyncedAt { get; set; }
    public bool KeysStale { get; set; }
}
