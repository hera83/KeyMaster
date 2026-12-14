using keymaster.Data.Models;
using keymaster.Infrastructure.Secrets;
using keymaster.Managers.Services.Dtos;
using keymaster.Managers.Services.Interfaces;
using keymaster.Repositories.KeyMetadataEntries.Interfaces;
using keymaster.Repositories.Secrets.Dtos;
using keymaster.Repositories.Secrets.Interfaces;
using keymaster.Repositories.Services.Dtos;
using keymaster.Repositories.Services.Interfaces;
using keymaster.Repositories.UserServiceScopes.Dtos;
using keymaster.Repositories.UserServiceScopes.Interfaces;

namespace keymaster.Managers.Services;

/// <summary>
/// Service-registret: services og deres nøgler i secret store, og brugernes adgang pr. miljø og service.
/// Nøglernes værdier forlader aldrig manageren: de krypteres i secret store, og servicen gemmer kun id'erne.
/// </summary>
public class ServiceManager(
    IServiceRepository serviceRepository,
    IUserServiceScopeRepository userServiceScopeRepository,
    ISecretRepository secretRepository,
    IKeyMetadataEntryRepository keyMetadataEntryRepository) : IServiceManager
{
    public Task<ServiceSearchResultDto> SearchAsync(SearchServicesDto search, CancellationToken cancellationToken = default) =>
        serviceRepository.SearchAsync(search, cancellationToken);

    public Task<ServiceFilterOptionsDto> GetFilterOptionsAsync(ServiceAccessDto access, CancellationToken cancellationToken = default) =>
        serviceRepository.GetFilterOptionsAsync(access, cancellationToken);

    public Task<ServiceDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        serviceRepository.GetByIdAsync(id, cancellationToken);

    public async Task<(SaveServiceResult Result, ServiceDto? Service)> RegisterAsync(
        SaveServiceDto service, string masterKey, string? monitorKey, CancellationToken cancellationToken = default)
    {
        var masterSecret = await secretRepository.CreateAsync(
            new CreateSecretDto { Purpose = SecretPurposes.ServiceMasterKey, Value = masterKey }, cancellationToken);
        var monitorSecret = string.IsNullOrEmpty(monitorKey)
            ? null
            : await secretRepository.CreateAsync(new CreateSecretDto { Purpose = SecretPurposes.ServiceMonitorKey, Value = monitorKey }, cancellationToken);

        var dto = new CreateServiceDto
        {
            Name = service.Name,
            Environment = service.Environment,
            Group = service.Group,
            Description = service.Description,
            OwnerName = service.OwnerName,
            OwnerEmail = service.OwnerEmail,
            Version = service.Version,
            ProjectType = service.ProjectType,
            BaseUrl = service.BaseUrl,
            OpenApiUrl = service.OpenApiUrl,
            KeyControllerUrl = service.KeyControllerUrl,
            RestUrl = service.RestUrl,
            McpUrl = service.McpUrl,
            MasterKeySecretId = masterSecret.Id,
            MonitorKeySecretId = monitorSecret?.Id
        };

        var (result, created) = await serviceRepository.CreateAsync(dto, cancellationToken);
        if (result != SaveServiceResult.Success)
        {
            // Servicen blev ikke oprettet: nøglerne må ikke blive liggende uden ejer.
            await secretRepository.DeleteAsync(masterSecret.Id, cancellationToken);
            if (monitorSecret is not null)
            {
                await secretRepository.DeleteAsync(monitorSecret.Id, cancellationToken);
            }
        }

        return (result, created);
    }

    public Task<(SaveServiceResult Result, ServiceDto? Service)> UpdateAsync(
        Guid id, SaveServiceDto service, Guid expectedStamp, CancellationToken cancellationToken = default) =>
        serviceRepository.UpdateAsync(id, service, expectedStamp, cancellationToken);

    public Task<ServiceKeyResult> ReplaceMasterKeyAsync(Guid id, string masterKey, CancellationToken cancellationToken = default) =>
        SetKeyAsync(id, ServiceCredentialPurpose.Master, SecretPurposes.ServiceMasterKey, masterKey, cancellationToken);

    public async Task<ServiceKeyResult> SetMonitorKeyAsync(Guid id, string monitorKey, CancellationToken cancellationToken = default)
    {
        var result = await SetKeyAsync(id, ServiceCredentialPurpose.Monitor, SecretPurposes.ServiceMonitorKey, monitorKey, cancellationToken);
        if (result is ServiceKeyResult.Added or ServiceKeyResult.Replaced)
        {
            // En nøgle, der er sat i hånden, er ikke KeyMasters egen. Den tidligere systemnøgle mister markeringen.
            await keyMetadataEntryRepository.ClearSystemKeyAsync(id, cancellationToken);
        }

        return result;
    }

    public async Task<ServiceKeyResult> RemoveMonitorKeyAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var service = await serviceRepository.GetByIdAsync(id, cancellationToken);
        if (service is null)
        {
            return ServiceKeyResult.NotFound;
        }
        if (service.Status == ServiceStatus.Archived)
        {
            return ServiceKeyResult.InvalidStatus;
        }

        var secretId = await serviceRepository.RemoveCredentialAsync(id, ServiceCredentialPurpose.Monitor, cancellationToken);
        if (secretId is null)
        {
            return ServiceKeyResult.NotSet;
        }

        await secretRepository.DeleteAsync(secretId.Value, cancellationToken);
        await keyMetadataEntryRepository.ClearSystemKeyAsync(id, cancellationToken);
        return ServiceKeyResult.Removed;
    }

    public Task<(SaveServiceResult Result, ServiceDto? Service)> ArchiveAsync(Guid id, string reason, CancellationToken cancellationToken = default) =>
        serviceRepository.ArchiveAsync(id, reason, cancellationToken);

    public Task<(SaveServiceResult Result, ServiceDto? Service)> RestoreAsync(Guid id, CancellationToken cancellationToken = default) =>
        serviceRepository.RestoreAsync(id, cancellationToken);

    public Task<(SaveServiceResult Result, ServiceDto? Service)> PauseAsync(Guid id, CancellationToken cancellationToken = default) =>
        serviceRepository.PauseAsync(id, cancellationToken);

    public Task<(SaveServiceResult Result, ServiceDto? Service)> ResumeAsync(Guid id, CancellationToken cancellationToken = default) =>
        serviceRepository.ResumeAsync(id, cancellationToken);

    public Task<List<ServiceSummaryDto>> GetSummariesAsync(CancellationToken cancellationToken = default) =>
        serviceRepository.GetSummariesAsync(cancellationToken);

    public Task<UserServiceAccessDto> GetUserAccessAsync(Guid userId, CancellationToken cancellationToken = default) =>
        userServiceScopeRepository.GetByUserAsync(userId, cancellationToken);

    public Task<bool> SetUserAccessAsync(Guid userId, UserServiceAccessDto access, CancellationToken cancellationToken = default) =>
        userServiceScopeRepository.ReplaceAsync(userId, access, cancellationToken);

    private async Task<ServiceKeyResult> SetKeyAsync(
        Guid id, ServiceCredentialPurpose purpose, string secretPurpose, string value, CancellationToken cancellationToken)
    {
        var service = await serviceRepository.GetByIdAsync(id, cancellationToken);
        if (service is null)
        {
            return ServiceKeyResult.NotFound;
        }
        if (service.Status == ServiceStatus.Archived)
        {
            return ServiceKeyResult.InvalidStatus;
        }

        var credential = service.CredentialFor(purpose);
        if (credential is not null && await secretRepository.ReplaceAsync(credential.SecretId, value, cancellationToken) is not null)
        {
            await serviceRepository.MarkCredentialRotatedAsync(id, purpose, cancellationToken);
            return ServiceKeyResult.Replaced;
        }

        var secret = await secretRepository.CreateAsync(new CreateSecretDto { Purpose = secretPurpose, Value = value }, cancellationToken);
        if (credential is not null)
        {
            // Rækken pegede på en hemmelighed, der ikke findes mere. Erstat henvisningen.
            await serviceRepository.RemoveCredentialAsync(id, purpose, cancellationToken);
        }

        if (!await serviceRepository.AddCredentialAsync(id, purpose, secret.Id, cancellationToken))
        {
            await secretRepository.DeleteAsync(secret.Id, cancellationToken);
            return ServiceKeyResult.NotFound;
        }

        return credential is null ? ServiceKeyResult.Added : ServiceKeyResult.Replaced;
    }
}
