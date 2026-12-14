namespace keymaster.Repositories.McpToolTests.Dtos;

/// <summary>En godkendelse af et tool som tool-test. En ny godkendelse af samme tool erstatter den gamle.</summary>
public class SaveMcpToolTestDto
{
    public Guid ServiceId { get; set; }
    public string ToolName { get; set; } = string.Empty;
    public string ArgumentsJson { get; set; } = "{}";
    public string? ExpectedText { get; set; }
    public string ApprovedBy { get; set; } = string.Empty;
    public DateTime ApprovedAt { get; set; }
}
