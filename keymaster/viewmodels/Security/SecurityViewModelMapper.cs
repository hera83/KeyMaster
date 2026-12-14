using keymaster.Infrastructure.Settings;
using keymaster.Managers.Settings.Dtos;
using keymaster.ViewModels.Shared;

namespace keymaster.ViewModels.Security;

public static class SecurityViewModelMapper
{
    public static IndexSecurityViewModel ToIndexSecurityViewModel(this SettingsDto dto, SecurityStatusDto status, SystemSettingsSnapshot current) => new()
    {
        Fields = dto.ToSettingFields(),
        Stamp = dto.Stamp,
        Status = status.ToSecurityStatusViewModel(current)
    };

    /// <summary>Formularen igen med de indsendte værdier og det oprindelige fingeraftryk.</summary>
    public static IndexSecurityViewModel WithDisplay(this IndexSecurityViewModel model, SettingsDto dto, SecurityStatusDto status, SystemSettingsSnapshot current) => new()
    {
        Fields = dto.ToSettingFields(model.Fields.ToSettingValues()),
        Stamp = model.Stamp,
        Status = status.ToSecurityStatusViewModel(current)
    };

    private static SecurityStatusViewModel ToSecurityStatusViewModel(this SecurityStatusDto status, SystemSettingsSnapshot current) => new()
    {
        CurrentKeyId = status.CurrentKeyId,
        PreviousKeyIds = status.PreviousKeyIds,
        KeyUsage = [.. status.KeyUsage.Select(x => new SecretKeyUsageViewModel
        {
            KeyId = x.KeyId,
            Count = x.Count,
            State = x.IsCurrent ? "Aktuel" : x.IsLoaded ? "Tidligere" : "Ikke indlæst",
            Tone = x.IsCurrent ? "green" : x.IsLoaded ? "amber" : "red"
        })],
        SecretCount = status.KeyUsage.Sum(x => x.Count),
        ReencryptableSecrets = status.ReencryptableSecrets,
        UnknownKeySecrets = status.UnknownKeySecrets,
        ActiveUsers = status.ActiveUsers,
        Administrators = status.Administrators,
        AdministratorsWithMfa = status.AdministratorsWithMfa,
        PrivilegedWithoutMfa = status.PrivilegedWithoutMfa,
        MonitorHeartbeatAt = status.MonitorHeartbeatAt,
        MonitorRunning = status.MonitorRunning,
        AllowedDestinations = status.AllowedDestinations,
        AllowedDestinationsWithHttp = status.AllowedDestinationsWithHttp,
        RequireMfa = current.RequireMfaForPrivilegedRoles,
        RequireAllowlistForPublicAddresses = current.RequireAllowlistForPublicAddresses,
        ReauthenticationMinutes = current.ReauthenticationMinutes,
        SessionHours = current.SessionHours
    };
}
