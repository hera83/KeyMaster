using keymaster.Managers.Services.Dtos;
using keymaster.Repositories.Services.Dtos;
using keymaster.Repositories.UserServiceScopes.Dtos;

namespace keymaster.Managers.Services.Interfaces;

public interface IServiceManager
{
    Task<ServiceSearchResultDto> SearchAsync(SearchServicesDto search, CancellationToken cancellationToken = default);

    Task<ServiceFilterOptionsDto> GetFilterOptionsAsync(ServiceAccessDto access, CancellationToken cancellationToken = default);

    Task<ServiceDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Registrerer en service som Kladde. Master Key og den valgfri overvågningsnøgle gemmes krypteret i secret store,
    /// og servicen gemmer kun deres id'er. Afvises servicen (dublet), slettes nøglerne igen.
    /// </summary>
    Task<(SaveServiceResult Result, ServiceDto? Service)> RegisterAsync(
        SaveServiceDto service, string masterKey, string? monitorKey, CancellationToken cancellationToken = default);

    Task<(SaveServiceResult Result, ServiceDto? Service)> UpdateAsync(
        Guid id, SaveServiceDto service, Guid expectedStamp, CancellationToken cancellationToken = default);

    /// <summary>Erstatter Master Key i secret store (samme id) og sætter tidspunktet for skiftet.</summary>
    Task<ServiceKeyResult> ReplaceMasterKeyAsync(Guid id, string masterKey, CancellationToken cancellationToken = default);

    /// <summary>Tilføjer eller erstatter overvågningsnøglen.</summary>
    Task<ServiceKeyResult> SetMonitorKeyAsync(Guid id, string monitorKey, CancellationToken cancellationToken = default);

    /// <summary>Fjerner overvågningsnøglen og sletter den i secret store.</summary>
    Task<ServiceKeyResult> RemoveMonitorKeyAsync(Guid id, CancellationToken cancellationToken = default);

    Task<(SaveServiceResult Result, ServiceDto? Service)> ArchiveAsync(Guid id, string reason, CancellationToken cancellationToken = default);

    Task<(SaveServiceResult Result, ServiceDto? Service)> RestoreAsync(Guid id, CancellationToken cancellationToken = default);

    Task<(SaveServiceResult Result, ServiceDto? Service)> PauseAsync(Guid id, CancellationToken cancellationToken = default);

    Task<(SaveServiceResult Result, ServiceDto? Service)> ResumeAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Alle services til valg af adgang pr. service på brugersiden.</summary>
    Task<List<ServiceSummaryDto>> GetSummariesAsync(CancellationToken cancellationToken = default);

    Task<UserServiceAccessDto> GetUserAccessAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Erstatter brugerens adgang til miljøer og services. False, hvis brugeren ikke findes.</summary>
    Task<bool> SetUserAccessAsync(Guid userId, UserServiceAccessDto access, CancellationToken cancellationToken = default);
}
