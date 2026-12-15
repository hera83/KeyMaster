using keymaster.Repositories.KeyMetadataEntries.Dtos;
using keymaster.Repositories.Services.Dtos;

namespace keymaster.Repositories.KeyMetadataEntries.Interfaces;

/// <summary>
/// KeyMasters egne oplysninger om nøglerne. Skrive-metoderne opretter rækken, hvis nøglen ikke har en endnu.
/// Synkroniseringen ændrer aldrig rækkerne, kun afstemningen af handlinger med ukendt udfald.
/// </summary>
public interface IKeyMetadataEntryRepository
{
    Task<KeyMetadataEntryDto?> GetByRemoteKeyAsync(Guid remoteKeyId, CancellationToken cancellationToken = default);

    /// <summary>Gemmer forbruger, e-mails og noter og nulstiller beskeden fra seneste afstemning.</summary>
    Task<KeyMetadataEntryDto> SaveAsync(Guid serviceId, Guid remoteKeyId, SaveKeyMetadataDto dto, CancellationToken cancellationToken = default);

    /// <summary>Fjerner beskeden fra seneste afstemning (fx efter en ny rotation, der gav en værdi, brugeren har set).</summary>
    Task ClearOutcomeNoteAsync(Guid remoteKeyId, CancellationToken cancellationToken = default);

    /// <summary>Servicens systemnøgle (overvågningsnøglen, som KeyMaster har oprettet), eller null.</summary>
    Task<KeyMetadataEntryDto?> GetSystemKeyAsync(Guid serviceId, CancellationToken cancellationToken = default);

    /// <summary>Gør nøglen til servicens systemnøgle (overvågningsnøglen). Andre nøgler på servicen mister markeringen.</summary>
    Task SetSystemKeyAsync(Guid serviceId, Guid remoteKeyId, CancellationToken cancellationToken = default);

    /// <summary>Fjerner markeringen som systemnøgle fra alle servicens nøgler (overvågningsnøglen er skiftet eller fjernet).</summary>
    Task<int> ClearSystemKeyAsync(Guid serviceId, CancellationToken cancellationToken = default);

    /// <summary>Markerer nøglen som tilbagekaldt fra KeyMaster. Den er ikke længere systemnøgle.</summary>
    Task MarkRevokedAsync(Guid serviceId, Guid remoteKeyId, DateTime revokedAt, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gemmer en oprettelse med ukendt udfald (uden nøgle endnu) med navnet, starttidspunktet og de lokale felter,
    /// så de kan knyttes til nøglen, når en synkronisering finder den.
    /// </summary>
    Task<KeyMetadataEntryDto> AddPendingCreateAsync(
        Guid serviceId, string name, DateTime since, SaveKeyMetadataDto dto, CancellationToken cancellationToken = default);

    /// <summary>Gemmer en rotation med ukendt udfald på nøglen.</summary>
    Task SetPendingRolloverAsync(Guid serviceId, Guid remoteKeyId, DateTime since, CancellationToken cancellationToken = default);

    /// <summary>Servicens handlinger med ukendt udfald, ældste først.</summary>
    Task<List<KeyMetadataEntryDto>> GetPendingAsync(Guid serviceId, CancellationToken cancellationToken = default);

    /// <summary>Oprettelser med ukendt udfald på services, brugeren har adgang til (evt. kun én service), nyeste først.</summary>
    Task<List<PendingKeyCreateDto>> GetPendingCreatesAsync(ServiceAccessDto access, Guid? serviceId, CancellationToken cancellationToken = default);

    /// <summary>Knytter en oprettelse med ukendt udfald til nøglen, som afstemningen fandt. False, hvis rækken ikke venter længere.</summary>
    Task<bool> LinkPendingCreateAsync(Guid id, Guid remoteKeyId, string note, CancellationToken cancellationToken = default);

    /// <summary>Afslutter en handling med ukendt udfald og gemmer resultatet. False, hvis rækken ikke venter længere.</summary>
    Task<bool> ResolvePendingAsync(Guid id, string? note, CancellationToken cancellationToken = default);

    /// <summary>Sletter rækken (en oprettelse, der viste sig ikke at være udført). True, hvis den fandtes.</summary>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
