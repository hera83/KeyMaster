using keymaster.Repositories.ApiDocuments.Dtos;
using keymaster.Repositories.McpCatalogSnapshots.Dtos;
using keymaster.Repositories.Services.Dtos;

namespace keymaster.Managers.Documentation.Dtos;

/// <summary>Én service i dokumentationen: servicen med adresser og synkronisering, det hentede OpenAPI-dokument og det seneste MCP-katalog.</summary>
public class DocumentationServiceDto
{
    public ServiceDto Service { get; set; } = new();

    /// <summary>Det hentede OpenAPI-dokument uden indhold, eller null, hvis det aldrig er forsøgt hentet.</summary>
    public ApiDocumentSummaryDto? OpenApi { get; set; }

    /// <summary>Det seneste komplette MCP-katalog uden indhold, eller null.</summary>
    public McpCatalogSummaryDto? McpCatalog { get; set; }
}
