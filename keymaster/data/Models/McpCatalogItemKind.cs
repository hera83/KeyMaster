using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>Hvad en post i et MCP-katalog er. Gemmes som tekst.</summary>
public enum McpCatalogItemKind
{
    [Display(Name = "Tool")]
    Tool,

    [Display(Name = "Prompt")]
    Prompt,

    [Display(Name = "Resource")]
    Resource,

    [Display(Name = "Resource-skabelon")]
    ResourceTemplate
}
