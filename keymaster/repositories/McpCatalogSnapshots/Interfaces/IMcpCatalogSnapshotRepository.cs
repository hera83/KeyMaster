using keymaster.Repositories.McpCatalogSnapshots.Dtos;

namespace keymaster.Repositories.McpCatalogSnapshots.Interfaces;

public interface IMcpCatalogSnapshotRepository
{
    /// <summary>Det seneste komplette katalog for servicen, eller null.</summary>
    Task<McpCatalogSnapshotDto?> GetLatestAsync(Guid serviceId, CancellationToken cancellationToken = default);

    /// <summary>Kataloget blev set igen uændret: opdaterer LastSeenAt. False, hvis det ikke findes.</summary>
    Task<bool> TouchAsync(Guid snapshotId, DateTime seenAt, CancellationToken cancellationToken = default);

    /// <summary>Gemmer et nyt katalog og ændringerne mod det forrige i én transaktion og rydder op i gamle kataloger.</summary>
    Task<McpCatalogSnapshotDto> AddAsync(CreateMcpCatalogSnapshotDto snapshot, Guid? previousSnapshotId,
        IReadOnlyCollection<CreateMcpCatalogChangeDto> changes, CancellationToken cancellationToken = default);

    /// <summary>Servicens ændringer, nyeste først.</summary>
    Task<List<McpCatalogChangeDto>> GetChangesAsync(Guid serviceId, int take, CancellationToken cancellationToken = default);

    /// <summary>Antal ændringer siden tidspunktet.</summary>
    Task<int> CountChangesSinceAsync(Guid serviceId, DateTime since, CancellationToken cancellationToken = default);
}
