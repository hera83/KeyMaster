using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>Hvad der er ændret i en post mellem to komplette MCP-kataloger. Gemmes som tekst.</summary>
public enum McpCatalogChangeKind
{
    [Display(Name = "Tilføjet")]
    Added,

    [Display(Name = "Fjernet")]
    Removed,

    [Display(Name = "Input schema ændret")]
    InputSchemaChanged,

    [Display(Name = "Output schema ændret")]
    OutputSchemaChanged,

    [Display(Name = "Annotationer ændret")]
    AnnotationsChanged,

    [Display(Name = "Argumenter ændret")]
    ArgumentsChanged,

    [Display(Name = "Beskrivelse ændret")]
    DescriptionChanged,

    [Display(Name = "Titel ændret")]
    TitleChanged,

    [Display(Name = "Andet ændret")]
    OtherChanged
}
