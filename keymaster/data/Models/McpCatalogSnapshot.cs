namespace keymaster.Data.Models;

/// <summary>
/// Et komplet MCP-katalog fra en service (tools, prompts og resources), hentet med overvågningsnøglen. Gemmes kun, når hele
/// kataloget er hentet, og kun når det er forskelligt fra det forrige (Hash). Ellers opdateres LastSeenAt. CatalogJson er
/// kanonisk JSON (sorterede nøgler) og er utroværdig tekst fra servicen: den vises altid som tekst og bruges aldrig som
/// instruktioner. Indeholder aldrig resultater af tool-kald.
/// </summary>
public class McpCatalogSnapshot : EntityBase
{
    public Guid ServiceId { get; set; }
    public Service? Service { get; set; }

    /// <summary>Første gang kataloget blev set (UTC).</summary>
    public DateTime DiscoveredAt { get; set; }

    /// <summary>Seneste gang det samme katalog blev hentet helt (UTC).</summary>
    public DateTime LastSeenAt { get; set; }

    /// <summary>Antal komplette hentninger i træk med netop dette katalog (1, når det er nyt). Bruges til raskmelding af alarmen MCP-katalog ændret.</summary>
    public int SeenCount { get; set; } = 1;

    /// <summary>SHA-256 af CatalogJson (lowercase hex).</summary>
    public string Hash { get; set; } = string.Empty;

    public int ToolCount { get; set; }
    public int PromptCount { get; set; }
    public int ResourceCount { get; set; }

    public string? ProtocolVersion { get; set; }
    public string? ServerName { get; set; }
    public string? ServerVersion { get; set; }

    public string CatalogJson { get; set; } = string.Empty;
}
