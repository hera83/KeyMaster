namespace keymaster.Services.McpMonitor.Dtos.Results;

/// <summary>Protokolkontrollen: forbindelse og protokolforhandling (server/discover eller initialize). Viser også, hvad serveren annoncerer.</summary>
public sealed class McpProbeResultDto : McpResultDto
{
    public bool HasTools { get; init; }

    public bool HasPrompts { get; init; }

    public bool HasResources { get; init; }
}
