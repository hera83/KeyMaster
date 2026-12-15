using keymaster.Managers.Keys.Dtos;
using keymaster.Repositories.Consumers.Dtos;
using keymaster.Repositories.RemoteKeys.Dtos;
using keymaster.Repositories.Services.Dtos;

namespace keymaster.Managers.Keys.Interfaces;

/// <summary>
/// Fælles API-nøgler på services og deres forbrugere. Ændringer sendes til servicens KeyController under servicens lease,
/// og kopien (RemoteKeys) opdateres med servicens eget svar. Hver handling skrives i revisionsloggen.
/// Kalderen har kontrolleret rolle og adgang til servicen.
/// </summary>
public interface IKeyManager
{
    /// <summary>Nøgler på tværs af services og oprettelser, der venter på afstemning, inden for brugerens adgang.</summary>
    Task<KeyListDto> SearchAsync(SearchRemoteKeysDto search, CancellationToken cancellationToken = default);

    /// <summary>Én nøgle (RemoteKeys.Id) med service, lokale oplysninger, status og de handlinger, der kan bruges.</summary>
    Task<KeyDetailsDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Servicen (til fanen API-nøgler og formularerne).</summary>
    Task<ServiceDto?> GetServiceAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Services med adgang, der ikke er arkiveret (med status), og alle forbrugere til formularer og filtre.</summary>
    Task<KeyFormOptionsDto> GetFormOptionsAsync(ServiceAccessDto access, CancellationToken cancellationToken = default);

    /// <summary>
    /// Opretter nøglen på servicen. Ved succes indeholder resultatet den rå nøgle, der kun vises én gang.
    /// Ved ukendt udfald gemmes en ventende oprettelse, som afstemmes ved næste synkronisering. Den gentages aldrig automatisk.
    /// </summary>
    Task<KeyActionResultDto> CreateAsync(CreateKeyDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retter nøglen. Ændres kun lokale felter (forbruger, e-mails og noter), kontaktes servicen ikke.
    /// <paramref name="expectedVersion"/> er RemoteUpdatedAt.Ticks fra den viste side.
    /// </summary>
    Task<KeyActionResultDto> UpdateAsync(Guid id, KeyFieldsDto dto, long expectedVersion, CancellationToken cancellationToken = default);

    /// <summary>Giver nøglen en ny udløbsdato (UTC) på servicen.</summary>
    Task<KeyActionResultDto> RenewAsync(Guid id, DateTime expiresAt, long expectedVersion, CancellationToken cancellationToken = default);

    /// <summary>Slår nøglen fra (false) eller til igen (true) på servicen.</summary>
    Task<KeyActionResultDto> SetActiveAsync(Guid id, bool active, string? reason, long expectedVersion, CancellationToken cancellationToken = default);

    /// <summary>
    /// Giver nøglen en ny værdi. Den gamle holder op med at virke med det samme for både REST og MCP.
    /// For overvågningsnøglen gemmes den nye værdi i secret store og returneres ikke.
    /// </summary>
    Task<KeyActionResultDto> RotateAsync(Guid id, string reason, long expectedVersion, CancellationToken cancellationToken = default);

    /// <summary>Sletter nøglen permanent på servicen. KeyMaster bevarer historikken med status Tilbagekaldt.</summary>
    Task<KeyActionResultDto> RevokeAsync(Guid id, string reason, long expectedVersion, CancellationToken cancellationToken = default);

    /// <summary>KeyMasters overvågningsnøgle på servicen (systemnøglen) med status, eller null, hvis KeyMaster ikke har oprettet en.</summary>
    Task<MonitorKeyDto?> GetMonitorKeyAsync(Guid serviceId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Skift overvågningsnøgle: roterer KeyMasters egen overvågningsnøgle på servicen, når den er aktiv, og opretter ellers
    /// "KeyMaster overvågning" og markerer den som systemnøgle. Den nye værdi gemmes i secret store og vises aldrig.
    /// Stopper med Pending, hvis en tidligere ændring af overvågningsnøglen har ukendt udfald.
    /// </summary>
    Task<KeyActionResultDto> ChangeMonitorKeyAsync(Guid serviceId, CancellationToken cancellationToken = default);

    /// <summary>Forbrugere med antal services og nøgler inden for brugerens adgang.</summary>
    Task<List<ConsumerListItemDto>> SearchConsumersAsync(ServiceAccessDto access, CancellationToken cancellationToken = default);

    Task<ConsumerDto?> GetConsumerAsync(Guid id, CancellationToken cancellationToken = default);

    Task<(SaveConsumerResult Result, ConsumerDto? Consumer)> CreateConsumerAsync(SaveConsumerDto dto, CancellationToken cancellationToken = default);

    Task<(SaveConsumerResult Result, ConsumerDto? Consumer)> UpdateConsumerAsync(Guid id, SaveConsumerDto dto, CancellationToken cancellationToken = default);

    /// <summary>Sletter forbrugeren. Nøglerne beholdes uden forbruger.</summary>
    Task<bool> DeleteConsumerAsync(Guid id, CancellationToken cancellationToken = default);
}
