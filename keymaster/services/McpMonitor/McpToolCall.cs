namespace keymaster.Services.McpMonitor;

/// <summary>Et kald af ét tool: navnet, argumenterne som et JSON-objekt og evt. en tekst, som svaret skal indeholde.</summary>
public sealed class McpToolCall(string name, string argumentsJson, string? expectedText = null)
{
    public string Name { get; } = name;

    public string ArgumentsJson { get; } = argumentsJson;

    public string? ExpectedText { get; } = expectedText;
}
