using keymaster.Data.Models;

namespace keymaster.Repositories.McpCatalogSnapshots.Dtos;

public class CreateMcpCatalogChangeDto
{
    public McpCatalogItemKind ItemKind { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public McpCatalogChangeKind ChangeKind { get; set; }
    public McpChangeSeverity Severity { get; set; }
}
