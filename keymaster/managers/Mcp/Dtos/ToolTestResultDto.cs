namespace keymaster.Managers.Mcp.Dtos;

public class ToolTestResultDto
{
    public ToolTestResult Result { get; set; }

    /// <summary>Forklaring ved NotSafe og Invalid.</summary>
    public string? Message { get; set; }
}
