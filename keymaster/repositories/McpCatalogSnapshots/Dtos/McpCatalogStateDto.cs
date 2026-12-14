namespace keymaster.Repositories.McpCatalogSnapshots.Dtos;

/// <summary>Det seneste katalog for en service uden indhold: hvornår det kom, hvor mange gange i træk det er set, og dets advarsler.</summary>
public class McpCatalogStateDto
{
    public Guid ServiceId { get; set; }
    public Guid SnapshotId { get; set; }
    public DateTime DiscoveredAt { get; set; }
    public int SeenCount { get; set; }

    /// <summary>Ændringerne med alvoren Advarsel i forhold til det forrige katalog (tom for det første katalog).</summary>
    public List<McpCatalogChangeDto> Warnings { get; set; } = [];
}
