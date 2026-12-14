namespace keymaster.Data.Models;

/// <summary>
/// Én ændring mellem to komplette MCP-kataloger (fx et tilføjet tool eller et ændret input schema). Det første katalog for en
/// service giver ingen ændringer, og et katalog, der ikke blev hentet helt, giver aldrig en ændring.
/// </summary>
public class McpCatalogChange : EntityBase
{
    public Guid ServiceId { get; set; }
    public Service? Service { get; set; }

    /// <summary>Det nye katalog. Null, når kataloget er ryddet op (kun de seneste kataloger pr. service gemmes).</summary>
    public Guid? SnapshotId { get; set; }
    public McpCatalogSnapshot? Snapshot { get; set; }

    /// <summary>Det forrige katalog, der blev sammenlignet med (id'et gemmes, også når kataloget er ryddet op).</summary>
    public Guid PreviousSnapshotId { get; set; }

    public DateTime DetectedAt { get; set; }
    public McpCatalogItemKind ItemKind { get; set; }

    /// <summary>Navnet (tools og prompts) eller URI'en (resources).</summary>
    public string ItemName { get; set; } = string.Empty;

    public McpCatalogChangeKind ChangeKind { get; set; }
    public McpChangeSeverity Severity { get; set; }
}
