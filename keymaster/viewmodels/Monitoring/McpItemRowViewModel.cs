namespace keymaster.ViewModels.Monitoring;

/// <summary>En prompt, resource eller resource template i kataloget på fanen MCP.</summary>
public class McpItemRowViewModel
{
    /// <summary>Navnet (prompts) eller URI'en (resources og templates).</summary>
    public string Name { get; set; } = string.Empty;
    public string KindText { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? MimeType { get; set; }
}
