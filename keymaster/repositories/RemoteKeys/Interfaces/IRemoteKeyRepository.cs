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

    Task<RemoteKeyDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Nøglen med servicens id, eller null.</summary>
    Task<RemoteKeyDto?> GetByRemoteIdAsync(Guid serviceId, Guid remoteId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Nøgler på tværs af services med servicen, forbrugeren og status, filtreret på brugerens adgang.
    /// Arkiverede services er ikke med. Sorteret efter service og navn.
    /// </summary>
    Task<RemoteKeySearchResultDto> SearchAsync(SearchRemoteKeysDto search, CancellationToken cancellationToken = default);

    /// <summary>
    /// Antal aktive nøgler pr. service (samme regel som status Aktiv i <see cref="SearchAsync"/>). Hver nøgle tælles én gang,
    /// også når den bruges til både REST og MCP. Services uden aktive nøgler er ikke med.
    /// </summary>
    Task<Dictionary<Guid, int>> CountActiveByServiceAsync(IReadOnlyCollection<Guid> serviceIds, DateTime now, CancellationToken cancellationToken = default);

    /// <summary>
    /// Skriver én nøgle, som servicen netop har svaret med (efter en handling i KeyMaster), og markerer den som til stede.
    /// Kaldes kun med servicens eget svar og under servicens lease, så synkroniseringen ikke skriver samtidig.
    /// </summary>
    Task<RemoteKeyDto> UpsertAsync(Guid serviceId, RemoteKeySnapshotItemDto key, DateTime seenAt, CancellationToken cancellationToken = default);

    /// <summary>
    /// Nøgler med det, notifikationerne skal bruge: udløb, revision, nøglens og forbrugerens e-mails og servicens navn, e-mail og
    /// synkronisering. Bruges af påmindelserne om udløb og af mails om fornyede og tilbagekaldte nøgler.
    /// </summary>
    Task<List<KeyNotificationTargetDto>> GetNotificationTargetsAsync(SearchKeyNotificationTargetsDto search, CancellationToken cancellationToken = default);

    /// <summary>Markerer nøglen som fjernet på servicen (fx efter tilbagekald eller 404). Rækken bevares. False, hvis den ikke var til stede.</summary>
    Task<bool> MarkRemovedAsync(Guid id, DateTime removedAt, CancellationToken cancellationToken = default);
}
