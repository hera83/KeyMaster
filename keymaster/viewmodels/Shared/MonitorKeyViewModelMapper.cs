using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Managers.Keys.Dtos;
using keymaster.Repositories.RemoteKeys.Dtos;
using keymaster.Repositories.Services.Dtos;
using keymaster.Services.KeyController;
using keymaster.ViewModels.ApiKeys;

namespace keymaster.ViewModels.Shared;

/// <summary>Knappen Skift overvågningsnøgle ud fra servicen og KeyMasters overvågningsnøgle.</summary>
public static class MonitorKeyViewModelMapper
{
    public static MonitorKeyActionViewModel ToMonitorKeyActionViewModel(
        this ServiceDto service, MonitorKeyDto? monitorKey, bool isAdministrator, string? returnUrl, string buttonClass = "btn",
        bool showManualLink = false) => new()
    {
        ServiceId = service.Id,
        ServiceName = service.Name,
        HasMonitorKey = service.CredentialFor(ServiceCredentialPurpose.Monitor) is not null,
        Key = monitorKey?.ToMonitorKeyViewModel(),
        IsAdministrator = isAdministrator,
        UnavailableReason = UnavailableReason(service, monitorKey?.Status == KeyStatus.Active),
        ReturnUrl = returnUrl,
        ButtonClass = buttonClass,
        ShowManualLink = showManualLink
    };

    public static MonitorKeyViewModel ToMonitorKeyViewModel(this MonitorKeyDto dto) => new()
    {
        KeyId = dto.KeyId,
        Name = dto.Name,
        KeyPreview = dto.KeyPreview,
        StatusText = dto.Status.GetDisplayName(),
        StatusTone = ApiKeysViewModelMapper.StatusTone(dto.Status),
        IsActive = dto.Status == KeyStatus.Active,
        ChangedAt = dto.ChangedAt.AsUtc()
    };

    /// <summary>Hvorfor KeyMaster ikke selv kan lave overvågningsnøglen på servicen, eller null.</summary>
    public static string? UnavailableReason(ServiceDto service, bool rotates)
    {
        if (service.Status != ServiceStatus.Active)
        {
            return service.Status switch
            {
                ServiceStatus.Draft => "Servicen er en kladde. Test Master Key på fanen KeyController, så kan KeyMaster lave overvågningsnøglen.",
                ServiceStatus.Paused => "Servicen er pauset. Genoptag den, så kan KeyMaster skifte overvågningsnøglen.",
                _ => "Servicen er arkiveret."
            };
        }

        var contract = KeyControllerContract.Find(service.ContractVersion);
        var capability = rotates ? KeyControllerCapability.RolloverKey : KeyControllerCapability.CreateKey;
        return contract is null
            ? $"KeyMaster kender ikke servicens kontrakt ({service.ContractVersion}), så KeyMaster kan ikke selv lave overvågningsnøglen."
            : contract.Supports(capability)
                ? null
                : $"Servicens kontrakt ({contract.DisplayName}) understøtter ikke {capability.GetDisplayName().ToLowerInvariant()}.";
    }
}
