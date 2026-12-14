using System.Globalization;
using keymaster.Data.Models;
using keymaster.Data.Seeds;
using keymaster.Repositories.NotificationProfiles.Dtos;

namespace keymaster.Repositories.NotificationProfiles.Mappers;

public static class NotificationProfileMapper
{
    // Ingen ToDtoExpression: ReminderDays er tekst i tabellen og en liste i Dto'en, og SQLite kan ikke dele teksten op.
    // Tabellen er lille (én regel pr. scope), så repositoriet læser hele rækker og mapper i hukommelsen.

    public static NotificationProfileDto ToDto(this NotificationProfile entity) => new()
    {
        Id = entity.Id,
        Scope = entity.Scope,
        ServiceId = entity.ServiceId,
        RemoteKeyId = entity.RemoteKeyId,
        ScopeKey = entity.ScopeKey,
        Enabled = entity.Enabled,
        ReminderDays = ParseDays(entity.ReminderDays),
        NotifyOnExpiry = entity.NotifyOnExpiry,
        NotifyOnRenewal = entity.NotifyOnRenewal,
        NotifyOnRevocation = entity.NotifyOnRevocation,
        NotifyOwner = entity.NotifyOwner,
        NotifySecondary = entity.NotifySecondary,
        NotifyServiceOwner = entity.NotifyServiceOwner,
        NotifyOperations = entity.NotifyOperations,
        EscalationDays = entity.EscalationDays,
        ExtraRecipients = entity.ExtraRecipients,
        OperationsRecipients = entity.OperationsRecipients,
        ConcurrencyStamp = entity.ConcurrencyStamp,
        UpdatedAt = entity.UpdatedAt,
        ScopeServiceId = entity.ServiceId ?? entity.RemoteKey?.ServiceId,
        ScopeServiceName = entity.Service?.Name ?? entity.RemoteKey?.Service?.Name,
        ScopeServiceEnvironment = entity.Service?.Environment ?? entity.RemoteKey?.Service?.Environment,
        ScopeKeyName = entity.RemoteKey?.Name
    };

    public static NotificationProfile ToEntity(this SaveNotificationProfileDto dto, NotificationProfileScope scope, Guid? scopeId)
    {
        var entity = new NotificationProfile
        {
            Scope = scope,
            ServiceId = scope == NotificationProfileScope.Service ? scopeId : null,
            RemoteKeyId = scope == NotificationProfileScope.Key ? scopeId : null,
            ScopeKey = ScopeKey(scope, scopeId)
        };
        dto.ApplyTo(entity);
        return entity;
    }

    public static void ApplyTo(this SaveNotificationProfileDto dto, NotificationProfile entity)
    {
        entity.Enabled = dto.Enabled;
        entity.ReminderDays = FormatDays(dto.ReminderDays);
        entity.NotifyOnExpiry = dto.NotifyOnExpiry;
        entity.NotifyOnRenewal = dto.NotifyOnRenewal;
        entity.NotifyOnRevocation = dto.NotifyOnRevocation;
        entity.NotifyOwner = dto.NotifyOwner;
        entity.NotifySecondary = dto.NotifySecondary;
        entity.NotifyServiceOwner = dto.NotifyServiceOwner;
        entity.NotifyOperations = dto.NotifyOperations;
        entity.EscalationDays = dto.EscalationDays;
        entity.ExtraRecipients = dto.ExtraRecipients;
        entity.OperationsRecipients = entity.Scope == NotificationProfileScope.Global ? dto.OperationsRecipients : null;
        entity.ConcurrencyStamp = Guid.NewGuid();
    }

    /// <summary>Scopets nøgle: "global", "service:{id}" eller "key:{id}".</summary>
    public static string ScopeKey(NotificationProfileScope scope, Guid? id) => scope switch
    {
        NotificationProfileScope.Global => NotificationProfileSeeder.GlobalScopeKey,
        NotificationProfileScope.Service => $"service:{id:N}",
        _ => $"key:{id:N}"
    };

    /// <summary>Dagene sorteret faldende uden dubletter, adskilt af komma.</summary>
    public static string FormatDays(IEnumerable<int> days) =>
        string.Join(",", days.Distinct().OrderDescending().Select(x => x.ToString(CultureInfo.InvariantCulture)));

    public static List<int> ParseDays(string? text) =>
        [.. (text ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => int.TryParse(x, NumberStyles.None, CultureInfo.InvariantCulture, out var day) ? day : 0)
            .Where(x => x > 0)
            .Distinct()
            .OrderDescending()];
}
