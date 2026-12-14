using keymaster.Data.Models;
using keymaster.Repositories.Services.Dtos;

namespace keymaster.Repositories.Services.Interfaces;

public interface IServiceRepository
{
    Task<ServiceSearchResultDto> SearchAsync(SearchServicesDto search, CancellationToken cancellationToken = default);

    Task<ServiceFilterOptionsDto> GetFilterOptionsAsync(ServiceAccessDto access, CancellationToken cancellationToken = default);

    Task<ServiceDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Alle services (også arkiverede), sorteret efter miljø og navn.</summary>
    Task<List<ServiceSummaryDto>> GetSummariesAsync(CancellationToken cancellationToken = default);

    /// <summary>Opretter servicen som Kladde med grænseflader og nøgler. Dubletter af navn eller KeyController-URL afvises.</summary>
    Task<(SaveServiceResult Result, ServiceDto? Service)> CreateAsync(CreateServiceDto dto, CancellationToken cancellationToken = default);

    /// <summary>Retter servicen, hvis den stadig har <paramref name="expectedStamp"/>. Arkiverede services kan ikke rettes.</summary>
    Task<(SaveServiceResult Result, ServiceDto? Service)> UpdateAsync(Guid id, SaveServiceDto dto, Guid expectedStamp, CancellationToken cancellationToken = default);

    /// <summary>Arkiverer servicen. Intet slettes.</summary>
    Task<(SaveServiceResult Result, ServiceDto? Service)> ArchiveAsync(Guid id, string reason, CancellationToken cancellationToken = default);

    /// <summary>Gendanner en arkiveret service som Pauset (var den aktiveret) eller Kladde. Dubletter kontrolleres igen.</summary>
    Task<(SaveServiceResult Result, ServiceDto? Service)> RestoreAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Aktiv → Pauset.</summary>
    Task<(SaveServiceResult Result, ServiceDto? Service)> PauseAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Pauset → Aktiv. Kun for en service, der har været aktiv (Master Key testet).</summary>
    Task<(SaveServiceResult Result, ServiceDto? Service)> ResumeAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Tilføjer en nøgle. False, hvis servicen ikke findes, eller den allerede har en nøgle med formålet.</summary>
    Task<bool> AddCredentialAsync(Guid serviceId, ServiceCredentialPurpose purpose, Guid secretId, CancellationToken cancellationToken = default);

    /// <summary>Fjerner nøglen og returnerer dens secret-id, så den, der kalder, kan slette hemmeligheden. Null, hvis der ingen er.</summary>
    Task<Guid?> RemoveCredentialAsync(Guid serviceId, ServiceCredentialPurpose purpose, CancellationToken cancellationToken = default);

    /// <summary>Sætter tidspunktet for skift af værdien og nulstiller "sidst valideret". False, hvis nøglen ikke findes.</summary>
    Task<bool> MarkCredentialRotatedAsync(Guid serviceId, ServiceCredentialPurpose purpose, CancellationToken cancellationToken = default);
}
