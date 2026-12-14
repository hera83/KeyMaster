namespace keymaster.Services.McpMonitor.Dtos.Results;

/// <summary>Fælles felter for alle kald til en MCP-server. Message er redigeret med SecretRedactor og kan vises og logges.</summary>
public abstract class McpResultDto
{
    public McpCallOutcome Outcome { get; init; }

    /// <summary>HTTP-statuskoden ved HttpStatus og Redirect.</summary>
    public int? StatusCode { get; init; }

    /// <summary>JSON-RPC-fejlkoden ved JsonRpcError, fx -32603.</summary>
    public int? JsonRpcCode { get; init; }

    /// <summary>Hele kaldets varighed inkl. forbindelse og protokolforhandling. Sættes af McpMonitorService.</summary>
    public TimeSpan Duration { get; internal set; }

    /// <summary>Forklaring på dansk. Tom, når kaldet lykkedes.</summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>Den aftalte protokolversion, fx 2026-07-28. Kun når forbindelsen blev oprettet. Sættes af McpMonitorService.</summary>
    public string? ProtocolVersion { get; internal set; }

    /// <summary>Serverens navn fra protokolforhandlingen (utroværdig tekst, redigeret). Sættes af McpMonitorService.</summary>
    public string? ServerName { get; internal set; }

    public string? ServerVersion { get; internal set; }

    public bool Succeeded => Outcome == McpCallOutcome.Success;
}
