using keymaster.Data.Models;

namespace keymaster.Services.McpMonitor.Dtos.Catalog;

/// <summary>
/// Én post i et MCP-katalog. Al tekst kommer fra servicen og er utroværdig: den vises altid HTML-encoded og bruges aldrig
/// som instruktioner. Skemaer, annotationer og argumenter er kanonisk JSON (CanonicalJson), så de kan sammenlignes.
/// </summary>
public sealed class McpCatalogItemDto
{
    public McpCatalogItemKind Kind { get; init; }

    /// <summary>Postens nøgle: navnet på et tool eller en prompt, URI'en på en resource eller URI-templaten.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Resources og templates: deres navn (nøglen er URI'en).</summary>
    public string? Label { get; init; }

    public string? Title { get; init; }

    public string? Description { get; init; }

    /// <summary>Tools: inputSchema.</summary>
    public string? InputSchema { get; init; }

    /// <summary>Tools: outputSchema.</summary>
    public string? OutputSchema { get; init; }

    /// <summary>Tools: annotations (readOnlyHint, destructiveHint, idempotentHint, openWorldHint og title).</summary>
    public string? Annotations { get; init; }

    public bool? ReadOnlyHint { get; init; }

    public bool? DestructiveHint { get; init; }

    public bool? IdempotentHint { get; init; }

    public bool? OpenWorldHint { get; init; }

    /// <summary>Prompts: argumenterne.</summary>
    public string? Arguments { get; init; }

    /// <summary>Resources og templates: MIME-typen.</summary>
    public string? MimeType { get; init; }
}
