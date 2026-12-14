namespace keymaster.Repositories.Services.Dtos;

/// <summary>Seneste test af Master Key mod servicens KeyController. Message er redigeret.</summary>
public class KeyControllerTestDto
{
    public DateTime TestedAt { get; set; }

    /// <summary>Navnet på KeyControllerOutcome (fx Success eller Unauthorized).</summary>
    public string Outcome { get; set; } = string.Empty;

    public string? Message { get; set; }
    public int? StatusCode { get; set; }
    public long? DurationMs { get; set; }
    public int? KeyCount { get; set; }
}
