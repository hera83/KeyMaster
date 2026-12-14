using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Data.Seeds;

/// <summary>
/// Standardreglerne: én regel for "Alle services" pr. hændelsestype med faste id'er. Mangler en, oprettes den. Eksisterende
/// regler ændres aldrig, så administratorens indstillinger bevares.
/// </summary>
public class AlarmRuleSeeder : ISeeder
{
    public const string AllScopeKey = "all";

    public static readonly AlarmRule[] Defaults =
    [
        Rule("0193b9a0-0000-7000-8000-000000000001", AlarmEventType.EndpointDown, AlarmPriority.Critical, 3, 2, 30, null),
        Rule("0193b9a0-0000-7000-8000-000000000002", AlarmEventType.MasterKeyRejected, AlarmPriority.Critical, 3, 2, 30, null),
        Rule("0193b9a0-0000-7000-8000-000000000003", AlarmEventType.CertificateExpiring, AlarmPriority.Warning, 1, 1, null, 14),
        Rule("0193b9a0-0000-7000-8000-000000000004", AlarmEventType.McpCatalogChanged, AlarmPriority.Warning, 1, 2, null, null),
        Rule("0193b9a0-0000-7000-8000-000000000005", AlarmEventType.SyncFailing, AlarmPriority.Warning, 3, 2, null, null),
        Rule("0193b9a0-0000-7000-8000-000000000006", AlarmEventType.MonitoringNotRunning, AlarmPriority.Critical, 1, 1, 30, null)
    ];

    public async Task SeedAsync(KeyMasterDbContext context, CancellationToken cancellationToken = default)
    {
        var existing = await context.AlarmRules.AsNoTracking()
            .Where(x => x.ScopeKey == AllScopeKey)
            .Select(x => x.EventType)
            .ToListAsync(cancellationToken);

        var missing = Defaults.Where(x => !existing.Contains(x.EventType)).ToList();
        if (missing.Count == 0)
        {
            return;
        }

        foreach (var rule in missing)
        {
            context.AlarmRules.Add(new AlarmRule
            {
                Id = rule.Id,
                EventType = rule.EventType,
                Scope = AlarmScope.All,
                ScopeKey = AllScopeKey,
                Priority = rule.Priority,
                Enabled = true,
                FailureThreshold = rule.FailureThreshold,
                RecoveryThreshold = rule.RecoveryThreshold,
                EscalateAfterMinutes = rule.EscalateAfterMinutes,
                ThresholdDays = rule.ThresholdDays
            });
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private static AlarmRule Rule(string id, AlarmEventType type, AlarmPriority priority, int failures, int recoveries, int? escalate, int? days) => new()
    {
        Id = new Guid(id),
        EventType = type,
        Scope = AlarmScope.All,
        ScopeKey = AllScopeKey,
        Priority = priority,
        FailureThreshold = failures,
        RecoveryThreshold = recoveries,
        EscalateAfterMinutes = escalate,
        ThresholdDays = days
    };
}
