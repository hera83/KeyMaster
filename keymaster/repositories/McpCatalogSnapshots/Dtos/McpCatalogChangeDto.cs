using keymaster.Data.Models;

namespace keymaster.Repositories.McpCatalogSnapshots.Dtos;

public class McpCatalogChangeDto
{
    public Guid Id { get; set; }
    public Guid ServiceId { get; set; }
    public Guid? SnapshotId { get; set; }
    public Guid PreviousSnapshotId { get; set; }
    public DateTime DetectedAt { get; set; }
    public McpCatalogItemKind ItemKind { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public McpCatalogChangeKind ChangeKind { get; set; }
    public McpChangeSeverity Severity { get; set; }
}
