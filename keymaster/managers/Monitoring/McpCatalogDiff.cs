using keymaster.Data.Models;
using keymaster.Repositories.McpCatalogSnapshots.Dtos;
using keymaster.Services.McpMonitor.Dtos.Catalog;

namespace keymaster.Managers.Monitoring;

/// <summary>
/// Sammenligner to komplette MCP-kataloger. Rene funktioner. Fjernede poster og ændrede skemaer, annotationer og
/// argumenter er advarsler, fordi de kan bryde klienter eller ændre, hvad et tool må. Nye poster og ændret titel,
/// beskrivelse eller anden metadata er information.
/// </summary>
public static class McpCatalogDiff
{
    public static List<CreateMcpCatalogChangeDto> Compare(IReadOnlyCollection<McpCatalogItemDto> previous, IReadOnlyCollection<McpCatalogItemDto> current)
    {
        var before = previous.GroupBy(Key).ToDictionary(x => x.Key, x => x.First());
        var after = current.GroupBy(Key).ToDictionary(x => x.Key, x => x.First());
        List<CreateMcpCatalogChangeDto> changes = [];

        foreach (var (key, item) in after.OrderBy(x => x.Key.Kind).ThenBy(x => x.Key.Name, StringComparer.Ordinal))
        {
            if (!before.TryGetValue(key, out var old))
            {
                changes.Add(Change(item, McpCatalogChangeKind.Added));
                continue;
            }

            if (old.InputSchema != item.InputSchema)
            {
                changes.Add(Change(item, McpCatalogChangeKind.InputSchemaChanged));
            }

            if (old.OutputSchema != item.OutputSchema)
            {
                changes.Add(Change(item, McpCatalogChangeKind.OutputSchemaChanged));
            }

            if (old.Annotations != item.Annotations)
            {
                changes.Add(Change(item, McpCatalogChangeKind.AnnotationsChanged));
            }

            if (old.Arguments != item.Arguments)
            {
                changes.Add(Change(item, McpCatalogChangeKind.ArgumentsChanged));
            }

            if (old.Title != item.Title)
            {
                changes.Add(Change(item, McpCatalogChangeKind.TitleChanged));
            }

            if (old.Description != item.Description)
            {
                changes.Add(Change(item, McpCatalogChangeKind.DescriptionChanged));
            }

            if (old.Label != item.Label || old.MimeType != item.MimeType)
            {
                changes.Add(Change(item, McpCatalogChangeKind.OtherChanged));
            }
        }

        foreach (var (key, item) in before.OrderBy(x => x.Key.Kind).ThenBy(x => x.Key.Name, StringComparer.Ordinal))
        {
            if (!after.ContainsKey(key))
            {
                changes.Add(Change(item, McpCatalogChangeKind.Removed));
            }
        }

        return changes;
    }

    public static McpChangeSeverity Severity(McpCatalogChangeKind kind) => kind switch
    {
        McpCatalogChangeKind.Removed or McpCatalogChangeKind.InputSchemaChanged or McpCatalogChangeKind.OutputSchemaChanged
            or McpCatalogChangeKind.AnnotationsChanged or McpCatalogChangeKind.ArgumentsChanged => McpChangeSeverity.Warning,
        _ => McpChangeSeverity.Information
    };

    private static (McpCatalogItemKind Kind, string Name) Key(McpCatalogItemDto item) => (item.Kind, item.Name);

    private static CreateMcpCatalogChangeDto Change(McpCatalogItemDto item, McpCatalogChangeKind kind) => new()
    {
        ItemKind = item.Kind,
        ItemName = item.Name,
        ChangeKind = kind,
        Severity = Severity(kind)
    };
}
