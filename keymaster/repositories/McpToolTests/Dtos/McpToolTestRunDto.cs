using keymaster.Data.Models;

namespace keymaster.Repositories.McpToolTests.Dtos;

/// <summary>Resultatet af én kørsel af en tool-test. Svarets indhold gemmes aldrig.</summary>
public class McpToolTestRunDto
{
    public DateTime RunAt { get; set; }
    public MonitorStatus Status { get; set; }
    public MonitorReason Reason { get; set; }
    public string? Message { get; set; }
    public long DurationMs { get; set; }
}
