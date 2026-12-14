namespace keymaster.ViewModels.Monitoring;

/// <summary>Et tool i kataloget på fanen MCP.</summary>
public class McpToolRowViewModel
{
    public string Name { get; set; } = string.Empty;
    public string? Title { get; set; }

    /// <summary>Beskrivelsen, forkortet til tabellen.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Read-only og ikke destruktiv i kataloget, så det kan godkendes som tool-test.</summary>
    public bool IsSafe { get; set; }
    public bool IsApproved { get; set; }

    /// <summary>Kolonnen Sikker test: Godkendt, Kan godkendes eller Nej.</summary>
    public string SafeText { get; set; } = string.Empty;
    public string SafeTone { get; set; } = "gray";
}
