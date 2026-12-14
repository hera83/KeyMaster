using System.Diagnostics;

namespace keymaster.Services.McpMonitor;

/// <summary>
/// Forbindelsen til en services MCP-server: adressen, timeout for hele kontrollen og overvågningsnøglen. Nøglen sendes kun
/// i headeren x-api-key og må aldrig logges, gemmes eller vises. ToString viser aldrig nøglen.
/// </summary>
[DebuggerDisplay("{ToString(),nq}")]
public sealed class McpConnection(Uri endpoint, TimeSpan timeout, string? apiKey = null)
{
    public Uri Endpoint { get; } = endpoint;

    public TimeSpan Timeout { get; } = timeout;

    internal string? ApiKey { get; } = apiKey;

    public bool HasApiKey => !string.IsNullOrEmpty(ApiKey);

    public override string ToString() => $"MCP {Endpoint.GetLeftPart(UriPartial.Path)}";
}
