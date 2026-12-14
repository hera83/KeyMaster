namespace keymaster.Data.Models;

/// <summary>
/// En godkendt, sikker tool-test (tilladelseslisten): ét tool på servicen, de argumenter, det kaldes med, og evt. en tekst,
/// svaret skal indeholde. Kun en administrator kan godkende, og kun tools, kataloget markerer som read-only og ikke destruktive.
/// Overvågningen kalder aldrig andre tools. Resultatet af kaldet gemmes ikke, kun status og en kort forklaring.
/// </summary>
public class McpToolTest : EntityBase
{
    public Guid ServiceId { get; set; }
    public Service? Service { get; set; }

    public string ToolName { get; set; } = string.Empty;

    /// <summary>Argumenterne som et JSON-objekt, fx {"id":"…"}. Må ikke indeholde nøgler eller persondata.</summary>
    public string ArgumentsJson { get; set; } = "{}";

    /// <summary>Tekst, som svaret skal indeholde. Uden tekst er testen bestået, når tool'et svarer uden fejl.</summary>
    public string? ExpectedText { get; set; }

    public bool Enabled { get; set; } = true;

    public string ApprovedBy { get; set; } = string.Empty;
    public DateTime ApprovedAt { get; set; }

    public DateTime? LastRunAt { get; set; }
    public MonitorStatus? LastStatus { get; set; }
    public MonitorReason? LastReason { get; set; }
    public string? LastMessage { get; set; }
    public long? LastDurationMs { get; set; }
}
