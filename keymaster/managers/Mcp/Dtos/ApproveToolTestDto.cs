namespace keymaster.Managers.Mcp.Dtos;

public class ApproveToolTestDto
{
    public string ToolName { get; set; } = string.Empty;

    /// <summary>Argumenterne som et JSON-objekt. Tom tekst er {}.</summary>
    public string? ArgumentsJson { get; set; }

    public string? ExpectedText { get; set; }

    /// <summary>Brugernavnet på den administrator, der godkender.</summary>
    public string ApprovedBy { get; set; } = string.Empty;
}
