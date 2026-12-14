using keymaster.Data.Models;

namespace keymaster.Repositories.McpToolTests.Dtos;

public class McpToolTestDto
{
    public Guid Id { get; set; }
    public Guid ServiceId { get; set; }
    public string ToolName { get; set; } = string.Empty;
    public string ArgumentsJson { get; set; } = "{}";
    public string? ExpectedText { get; set; }
    public bool Enabled { get; set; }
    public string ApprovedBy { get; set; } = string.Empty;
    public DateTime ApprovedAt { get; set; }
    public DateTime? LastRunAt { get; set; }
    public MonitorStatus? LastStatus { get; set; }
    public MonitorReason? LastReason { get; set; }
    public string? LastMessage { get; set; }
    public long? LastDurationMs { get; set; }
}
