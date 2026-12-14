using System.ComponentModel.DataAnnotations;
using keymaster.Data.Configurations;

namespace keymaster.ViewModels.Monitoring;

/// <summary>Formularen Godkend som tool-test på siden Inspicér MCP-tool.</summary>
public class ApproveToolTestFormViewModel
{
    [Required(ErrorMessage = "Tool'et mangler.")]
    [StringLength(McpToolTestConfiguration.ToolNameLength, ErrorMessage = "Tool-navnet er for langt.")]
    public string ToolName { get; set; } = string.Empty;

    [StringLength(McpToolTestConfiguration.ArgumentsLength, ErrorMessage = "Argumenterne må højst være {1} tegn.")]
    [Display(Name = "Argumenter (JSON)")]
    public string? ArgumentsJson { get; set; } = "{}";

    [StringLength(McpToolTestConfiguration.ExpectedTextLength, ErrorMessage = "Den forventede tekst må højst være {1} tegn.")]
    [Display(Name = "Svaret skal indeholde (valgfrit)")]
    public string? ExpectedText { get; set; }
}
