using System.Globalization;
using keymaster.Data.Models;
using keymaster.Infrastructure.Audit;
using keymaster.Infrastructure.Authentication;
using keymaster.Infrastructure.Secrets;
using keymaster.Infrastructure.Settings;
using keymaster.Infrastructure.Workers;
using keymaster.Managers.Settings.Dtos;
using keymaster.Managers.Settings.Interfaces;
using keymaster.Repositories.AllowedDestinations.Interfaces;
using keymaster.Repositories.Secrets.Dtos;
using keymaster.Repositories.Secrets.Interfaces;
using keymaster.Repositories.SystemSettings.Interfaces;
using keymaster.Repositories.Users.Interfaces;
using keymaster.Repositories.WorkerHeartbeats.Interfaces;

namespace keymaster.Managers.Settings;

/// <summary>
/// Administration → Generelt og Sikkerhed: systemindstillingerne (validering ud fra SystemSettingCatalog, gem med konfliktkontrol,
/// genindlæsning af SystemSettingsProvider og revisionslog), systemets sikkerhedstilstand og genkryptering af secret store.
/// </summary>
public class SettingsManager(
    ISystemSettingRepository systemSettingRepository,
    ISecretRepository secretRepository,
    IUserRepository userRepository,
    IWorkerHeartbeatRepository heartbeatRepository,
    IAllowedDestinationRepository allowedDestinationRepository,
    SystemSettingsProvider settings,
    SecretKeyRing keyRing,
    IAuditTrail auditTrail,
    TimeProvider timeProvider) : ISettingsManager
{
    public const int MaxReencryptPerRun = 10_000;

    public static IReadOnlyList<string> KeysFor(SettingsPage page) =>
        page == SettingsPage.Security ? SystemSettingCatalog.SecurityKeys : SystemSettingCatalog.GeneralKeys;

    public static string PageName(SettingsPage page) => page == SettingsPage.Security ? "Sikkerhed" : "Generelt";

    public async Task<SettingsDto> GetAsync(SettingsPage page, CancellationToken cancellationToken = default)
    {
        var current = await settings.ReloadAsync(cancellationToken);
        var keys = KeysFor(page);
        return new SettingsDto
        {
            Page = page,
            Keys = [.. keys],
            Values = keys.ToDictionary(x => x, current.Get, StringComparer.Ordinal),
            Defaults = keys.ToDictionary(x => x, x => settings.Defaults[x], StringComparer.Ordinal),
            Stamp = current.Fingerprint(keys)
        };
    }

    public async Task<SaveSettingsResultDto> SaveAsync(SettingsPage page, IReadOnlyDictionary<string, string?> values, string stamp, Guid? actorId,
        CancellationToken cancellationToken = default)
    {
        var current = await settings.ReloadAsync(cancellationToken);
        var keys = KeysFor(page);
        if (!string.Equals(current.Fingerprint(keys), stamp, StringComparison.Ordinal))
        {
            return new SaveSettingsResultDto { Result = SaveSettingsResult.Conflict };
        }

        var result = new SaveSettingsResultDto();
        Dictionary<string, string> next = new(StringComparer.Ordinal);
        foreach (var key in keys)
        {
            var definition = SystemSettingCatalog.Get(key);
            var normalized = SystemSettingCatalog.Normalize(definition, values.GetValueOrDefault(key), out var error);
            if (normalized is null)
            {
                result.Errors[key] = error ?? $"{definition.DisplayName} er ugyldig.";
            }
            else
            {
                next[key] = normalized;
            }
        }

        await ValidateTogetherAsync(page, next, current, actorId, result.Errors, cancellationToken);
        if (result.Errors.Count > 0)
        {
            result.Result = SaveSettingsResult.Invalid;
            return result;
        }

        var changedKeys = keys.Where(x => !string.Equals(current.Get(x), next[x], StringComparison.Ordinal)).ToList();
        if (changedKeys.Count == 0)
        {
            result.Result = SaveSettingsResult.Unchanged;
            return result;
        }

        // En værdi lig med standarden fra appsettings slettes, så den følger appsettings igen.
        await systemSettingRepository.SaveAsync(changedKeys.ToDictionary(
            x => x,
            x => string.Equals(next[x], settings.Defaults[x], StringComparison.Ordinal) ? null : next[x],
            StringComparer.Ordinal), cancellationToken);
        await settings.ReloadAsync(cancellationToken);

        result.Changes = AuditChanges.Describe([.. changedKeys.Select(x =>
        {
            var definition = SystemSettingCatalog.Get(x);
            return (definition.DisplayName, (string?)SystemSettingCatalog.Display(definition, current.Get(x)),
                (string?)SystemSettingCatalog.Display(definition, next[x]));
        })]);
        await auditTrail.RecordAsync(new AuditRecord
        {
            Action = AuditActions.SettingsUpdated,
            TargetType = AuditTargets.SystemSettings,
            TargetName = PageName(page),
            Changes = result.Changes
        }, cancellationToken);

        result.Result = SaveSettingsResult.Saved;
        return result;
    }

    public async Task<SecurityStatusDto> GetSecurityStatusAsync(CancellationToken cancellationToken = default)
    {
        var usage = await secretRepository.GetKeyUsageAsync(cancellationToken);
        var users = (await userRepository.GetAllAsync(cancellationToken)).Where(x => x.IsActive).ToList();
        var heartbeat = await heartbeatRepository.GetAsync(MonitoringSettings.HeartbeatName, cancellationToken);
        var destinations = await allowedDestinationRepository.GetAllAsync(cancellationToken);
        var now = timeProvider.GetUtcNow().UtcDateTime;

        return new SecurityStatusDto
        {
            CurrentKeyId = keyRing.CurrentKeyId,
            PreviousKeyIds = [.. keyRing.PreviousKeyIds],
            KeyUsage = usage,
            ReencryptableSecrets = usage.Where(x => !x.IsCurrent && x.IsLoaded).Sum(x => x.Count),
            UnknownKeySecrets = usage.Where(x => !x.IsLoaded).Sum(x => x.Count),
            ActiveUsers = users.Count,
            Administrators = users.Count(x => x.Role == UserRole.Administrator),
            AdministratorsWithMfa = users.Count(x => x.Role == UserRole.Administrator && x.TwoFactorEnabled),
            PrivilegedWithoutMfa = users.Count(x => MfaSettings.IsPrivileged(x.Role) && !x.TwoFactorEnabled),
            MonitorHeartbeatAt = heartbeat?.BeatAt,
            MonitorRunning = MonitoringSettings.IsAlive(heartbeat?.BeatAt, now),
            AllowedDestinations = destinations.Count,
            AllowedDestinationsWithHttp = destinations.Count(x => x.AllowHttp)
        };
    }

    public async Task<SecretReencryptResultDto> ReencryptSecretsAsync(CancellationToken cancellationToken = default)
    {
        var result = await secretRepository.ReencryptAsync(MaxReencryptPerRun, cancellationToken);
        await auditTrail.RecordAsync(new AuditRecord
        {
            Action = AuditActions.SecretStoreReencrypted,
            Result = result.UnknownKey > 0 || result.Remaining > 0 ? AuditResult.Failure : AuditResult.Success,
            TargetType = AuditTargets.SecretStore,
            TargetName = $"Aktuel nøgle {keyRing.CurrentKeyId}",
            Changes = string.Create(CultureInfo.InvariantCulture,
                $"Genkrypteret: {result.Reencrypted}; Ændret imens: {result.Changed}; Mangler: {result.Remaining}; Ukendt nøgle: {result.UnknownKey}"),
            Reason = keyRing.PreviousKeyIds.Count == 0
                ? "Ingen tidligere nøgler er indlæst (SecretStore:PreviousEncryptionKeys)."
                : $"Tidligere nøgler: {string.Join(", ", keyRing.PreviousKeyIds)}."
        }, cancellationToken);
        return result;
    }

    /// <summary>Regler på tværs af felterne, og at man ikke kan låse sig selv ude.</summary>
    private async Task ValidateTogetherAsync(SettingsPage page, Dictionary<string, string> next, SystemSettingsSnapshot current,
        Guid? actorId, Dictionary<string, string> errors, CancellationToken cancellationToken)
    {
        if (page == SettingsPage.General &&
            next.TryGetValue(SystemSettingKeys.RawRetentionDays, out var raw) &&
            next.TryGetValue(SystemSettingKeys.AggregateRetentionDays, out var aggregate) &&
            int.Parse(aggregate, CultureInfo.InvariantCulture) < int.Parse(raw, CultureInfo.InvariantCulture))
        {
            errors[SystemSettingKeys.AggregateRetentionDays] = "Aggregerede målinger skal gemmes mindst lige så længe som rå målinger.";
        }

        // Slås kravet om totrin til, skal administratoren selv have totrin, så man ikke bliver logget ud midt i arbejdet.
        if (page == SettingsPage.Security &&
            next.GetValueOrDefault(SystemSettingKeys.RequireMfa) == "true" && !current.RequireMfaForPrivilegedRoles)
        {
            var actor = actorId is { } id ? await userRepository.GetByIdAsync(id, cancellationToken) : null;
            if (actor is null || !actor.TwoFactorEnabled)
            {
                errors[SystemSettingKeys.RequireMfa] =
                    "Slå totrinsbekræftelse til for din egen bruger under Profil → Totrinsbekræftelse, før du kræver det for alle administratorer.";
            }
        }
    }
}
