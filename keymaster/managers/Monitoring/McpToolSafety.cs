using keymaster.Data.Models;
using keymaster.Services.McpMonitor.Dtos.Catalog;

namespace keymaster.Managers.Monitoring;

/// <summary>
/// Hvornår et tool må kaldes af overvågningen. Rene funktioner. Kun tools, som det seneste komplette katalog markerer som
/// read-only (readOnlyHint: true) og ikke destruktive, kan godkendes og kaldes. Uden readOnlyHint regnes et tool for at
/// ændre data (MCP-specifikationens standard). For et read-only tool har destructiveHint ingen betydning efter
/// specifikationen, men et tool, der alligevel er markeret som destruktivt, afvises.
/// </summary>
public static class McpToolSafety
{
    /// <summary>Hvorfor tool'et ikke må kaldes, eller null, når det er sikkert.</summary>
    public static string? Problem(McpCatalogItemDto? tool, bool hasCatalog)
    {
        if (!hasCatalog)
        {
            return "Kataloget er ikke hentet endnu, så KeyMaster kan ikke se, om tool'et er sikkert. Kør MCP-testen først.";
        }

        if (tool is null || tool.Kind != McpCatalogItemKind.Tool)
        {
            return "Tool'et findes ikke i det seneste katalog.";
        }

        if (tool.ReadOnlyHint != true)
        {
            return "Tool'et er ikke markeret som read-only (readOnlyHint) i kataloget.";
        }

        return tool.DestructiveHint == true ? "Tool'et er markeret som destruktivt (destructiveHint) i kataloget." : null;
    }
}
