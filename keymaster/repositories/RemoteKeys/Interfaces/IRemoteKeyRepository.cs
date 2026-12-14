using keymaster.Repositories.RemoteKeys.Dtos;

namespace keymaster.Repositories.RemoteKeys.Interfaces;

public interface IRemoteKeyRepository
{
    /// <summary>
    /// Skriver et komplet svar fra KeyController i én transaktion: nye nøgler tilføjes, kendte opdateres, og nøgler, der mangler,
    /// får tilstanden Removed. Intet slettes, og lokale felter overskrives ikke. Kaldes kun med et komplet, vellykket svar
    /// med unikke id'er.
    /// </summary>
    Task<ApplySnapshotResultDto> ApplySnapshotAsync(
        Guid serviceId, IReadOnlyCollection<RemoteKeySnapshotItemDto> keys, DateTime seenAt, CancellationToken cancellationToken = default);

    /// <summary>Alle nøgler for servicen, også fjernede, sorteret efter navn.</summary>
    Task<List<RemoteKeyDto>> GetByServiceAsync(Guid serviceId, CancellationToken cancellationToken = default);

    Task<RemoteKeyCountsDto> GetCountsAsync(Guid serviceId, CancellationToken cancellationToken = default);
}
