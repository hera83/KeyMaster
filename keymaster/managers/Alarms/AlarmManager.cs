using keymaster.Data.Configurations;
using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Audit;
using keymaster.Infrastructure.Time;
using keymaster.Managers.Alarms.Dtos;
using keymaster.Managers.Alarms.Interfaces;
using keymaster.Repositories.AlarmRules.Dtos;
using keymaster.Repositories.AlarmRules.Interfaces;
using keymaster.Repositories.MaintenanceWindows.Dtos;
using keymaster.Repositories.MaintenanceWindows.Interfaces;
using keymaster.Repositories.Services.Dtos;
using keymaster.Repositories.Services.Interfaces;

namespace keymaster.Managers.Alarms;

public class AlarmManager(
    IAlarmRuleRepository alarmRuleRepository,
    IMaintenanceWindowRepository maintenanceRepository,
    IServiceRepository serviceRepository,
    IAuditTrail auditTrail,
    DisplayTimeZone displayTimeZone,
    TimeProvider timeProvider) : IAlarmManager
{
    public const int MinThreshold = 1;
    public const int MaxThreshold = 20;
    public const int MinEscalateMinutes = 5;
    public const int MaxEscalateMinutes = 1440;
    public const int MinThresholdDays = 1;
    public const int MaxThresholdDays = 90;
    public const int MaxRecipients = 20;
    public const int MaxMaintenanceDays = 30;

    /// <summary>Et vindue må starte så langt tilbage i tiden (fx når det oprettes, efter arbejdet er begyndt).</summary>
    public static readonly TimeSpan MaxStartInPast = TimeSpan.FromHours(24);

    /// <summary>Afsluttede vinduer vises så længe på siden Vedligeholdelse.</summary>
    public const int EndedVisibleDays = 30;

    public Task<List<AlarmRuleDto>> GetRulesAsync(CancellationToken cancellationToken = default) =>
        alarmRuleRepository.GetAllAsync(cancellationToken);

    public Task<AlarmRuleDto?> GetRuleAsync(Guid id, CancellationToken cancellationToken = default) =>
        alarmRuleRepository.GetByIdAsync(id, cancellationToken);

    public async Task<List<ServiceSummaryDto>> GetServicesAsync(ServiceAccessDto access, CancellationToken cancellationToken = default) =>
        (await serviceRepository.GetSummariesAsync(cancellationToken))
        .Where(x => x.Status != ServiceStatus.Archived && access.Allows(x.Id, x.Environment))
        .OrderBy(x => x.Name).ThenBy(x => x.Environment)
        .ToList();

    public Task<ServiceDto?> GetServiceAsync(Guid id, CancellationToken cancellationToken = default) =>
        serviceRepository.GetByIdAsync(id, cancellationToken);

    public async Task<AlarmActionResultDto> CreateRuleAsync(SaveAlarmRuleDto dto, CancellationToken cancellationToken = default)
    {
        var (invalid, service) = await ValidateRuleAsync(dto, isNew: true, cancellationToken);
        if (invalid is not null)
        {
            return invalid;
        }

        var (result, rule) = await alarmRuleRepository.CreateAsync(dto, cancellationToken);
        if (result != SaveAlarmRuleResult.Success || rule is null)
        {
            return AlarmActionResultDto.Of(Map(result));
        }

        await auditTrail.RecordAsync(RuleRecord(rule, service, AuditActions.AlarmRuleCreated, AuditChanges.Values(
            ("Prioritet", rule.Priority.GetDisplayName()),
            ("Slået til", AuditChanges.YesNo(rule.Enabled)),
            ("Fejl i træk", rule.FailureThreshold.ToString()),
            ("Raske i træk", rule.RecoveryThreshold.ToString()),
            ("Eskalering", Minutes(rule.EscalateAfterMinutes)),
            ("Dage", rule.ThresholdDays?.ToString()),
            ("Modtagere", rule.Recipients))), cancellationToken);
        return AlarmActionResultDto.Of(AlarmActionResult.Success, rule.Id);
    }

    public async Task<AlarmActionResultDto> UpdateRuleAsync(Guid id, SaveAlarmRuleDto dto, Guid expectedStamp, CancellationToken cancellationToken = default)
    {
        var before = await alarmRuleRepository.GetByIdAsync(id, cancellationToken);
        if (before is null)
        {
            return AlarmActionResultDto.Of(AlarmActionResult.NotFound);
        }

        // Type og scope ændres aldrig ved rettelse.
        dto.EventType = before.EventType;
        dto.Scope = before.Scope;
        dto.Environment = before.Environment;
        dto.ServiceId = before.ServiceId;
        var (invalid, service) = await ValidateRuleAsync(dto, isNew: false, cancellationToken);
        if (invalid is not null)
        {
            return invalid;
        }

        var (result, rule) = await alarmRuleRepository.UpdateAsync(id, dto, expectedStamp, cancellationToken);
        if (result != SaveAlarmRuleResult.Success || rule is null)
        {
            return AlarmActionResultDto.Of(Map(result));
        }

        var changes = AuditChanges.Describe(
            ("Prioritet", before.Priority.GetDisplayName(), rule.Priority.GetDisplayName()),
            ("Slået til", AuditChanges.YesNo(before.Enabled), AuditChanges.YesNo(rule.Enabled)),
            ("Fejl i træk", before.FailureThreshold.ToString(), rule.FailureThreshold.ToString()),
            ("Raske i træk", before.RecoveryThreshold.ToString(), rule.RecoveryThreshold.ToString()),
            ("Eskalering", Minutes(before.EscalateAfterMinutes), Minutes(rule.EscalateAfterMinutes)),
            ("Dage", before.ThresholdDays?.ToString(), rule.ThresholdDays?.ToString()),
            ("Modtagere", before.Recipients, rule.Recipients));
        if (changes is not null)
        {
            await auditTrail.RecordAsync(RuleRecord(rule, service, AuditActions.AlarmRuleUpdated, changes), cancellationToken);
        }

        return AlarmActionResultDto.Of(AlarmActionResult.Success, rule.Id);
    }

    public async Task<AlarmActionResultDto> DeleteRuleAsync(Guid id, string reason, CancellationToken cancellationToken = default)
    {
        var rule = await alarmRuleRepository.GetByIdAsync(id, cancellationToken);
        if (rule is null)
        {
            return AlarmActionResultDto.Of(AlarmActionResult.NotFound);
        }

        var result = await alarmRuleRepository.DeleteAsync(id, cancellationToken);
        if (result != SaveAlarmRuleResult.Success)
        {
            return AlarmActionResultDto.Of(Map(result));
        }

        var record = RuleRecord(rule, null, AuditActions.AlarmRuleDeleted, null);
        record.Reason = reason;
        await auditTrail.RecordAsync(record, cancellationToken);
        return AlarmActionResultDto.Of(AlarmActionResult.Success, id);
    }

    public async Task<MaintenanceListDto> GetMaintenanceAsync(ServiceAccessDto access, CancellationToken cancellationToken = default)
    {
        var now = Now();
        var windows = await maintenanceRepository.GetRecentAsync(now.AddDays(-EndedVisibleDays), cancellationToken);
        return new MaintenanceListDto
        {
            Now = now,
            Windows = windows.Where(x => x.Scope switch
            {
                AlarmScope.All => true,
                AlarmScope.Environment => access.AllServices || (x.Environment is { } env && access.Environments.Contains(env)),
                _ => x.ServiceId is { } serviceId && x.ServiceEnvironment is { } serviceEnvironment && access.Allows(serviceId, serviceEnvironment)
            }).ToList()
        };
    }

    public Task<MaintenanceWindowDto?> GetMaintenanceWindowAsync(Guid id, CancellationToken cancellationToken = default) =>
        maintenanceRepository.GetByIdAsync(id, cancellationToken);

    public async Task<AlarmActionResultDto> CreateMaintenanceAsync(CreateMaintenanceWindowDto dto, CancellationToken cancellationToken = default)
    {
        var now = Now();
        dto.Reason = dto.Reason.Trim();
        if (dto.Reason.Length == 0)
        {
            return AlarmActionResultDto.Invalid(nameof(dto.Reason), "Skriv en årsag.");
        }

        if (dto.Reason.Length > MaintenanceWindowConfiguration.ReasonLength)
        {
            return AlarmActionResultDto.Invalid(nameof(dto.Reason), $"Årsagen må højst være {MaintenanceWindowConfiguration.ReasonLength} tegn.");
        }

        if (dto.EndAt <= dto.StartAt)
        {
            return AlarmActionResultDto.Invalid(nameof(dto.EndAt), "Slut skal være efter start.");
        }

        if (dto.EndAt <= now)
        {
            return AlarmActionResultDto.Invalid(nameof(dto.EndAt), "Slut skal være i fremtiden.");
        }

        if (dto.StartAt < now - MaxStartInPast)
        {
            return AlarmActionResultDto.Invalid(nameof(dto.StartAt), "Start må højst være 24 timer tilbage i tiden.");
        }

        if (dto.EndAt - dto.StartAt > TimeSpan.FromDays(MaxMaintenanceDays))
        {
            return AlarmActionResultDto.Invalid(nameof(dto.EndAt), $"Et vindue må højst vare {MaxMaintenanceDays} dage.");
        }

        var (invalid, service) = await ValidateScopeAsync(dto.Scope, dto.Environment, dto.ServiceId, cancellationToken);
        if (invalid is not null)
        {
            return invalid;
        }

        var window = await maintenanceRepository.CreateAsync(dto, cancellationToken);
        await auditTrail.RecordAsync(MaintenanceRecord(window, service, AuditActions.MaintenanceCreated,
            $"Fra {displayTimeZone.Format(window.StartAt)} til {displayTimeZone.Format(window.EndAt)}", window.Reason), cancellationToken);
        return AlarmActionResultDto.Of(AlarmActionResult.Success, window.Id);
    }

    public async Task<AlarmActionResultDto> EndMaintenanceAsync(Guid id, string endedBy, string reason, CancellationToken cancellationToken = default)
    {
        var window = await maintenanceRepository.GetByIdAsync(id, cancellationToken);
        if (window is null)
        {
            return AlarmActionResultDto.Of(AlarmActionResult.NotFound);
        }

        var now = Now();
        if (!await maintenanceRepository.EndAsync(id, now, endedBy, cancellationToken))
        {
            return AlarmActionResultDto.Of(AlarmActionResult.AlreadyEnded);
        }

        var service = window.ServiceId is { } serviceId ? await serviceRepository.GetByIdAsync(serviceId, cancellationToken) : null;
        var text = window.StartAt.AsUtc() > now
            ? $"Planlagt vindue aflyst (skulle have kørt fra {displayTimeZone.Format(window.StartAt)} til {displayTimeZone.Format(window.EndAt)})"
            : $"Afsluttet før tid (planlagt slut {displayTimeZone.Format(window.EndAt)})";
        await auditTrail.RecordAsync(MaintenanceRecord(window, service, AuditActions.MaintenanceEnded, text, reason), cancellationToken);
        return AlarmActionResultDto.Of(AlarmActionResult.Success, id);
    }

    /// <summary>Kontrollerer felterne og scopet. Normaliserer modtagerne og fjerner felter, der ikke gælder typen.</summary>
    private async Task<(AlarmActionResultDto? Invalid, ServiceDto? Service)> ValidateRuleAsync(SaveAlarmRuleDto dto, bool isNew, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(dto.EventType) || !Enum.IsDefined(dto.Priority))
        {
            return (AlarmActionResultDto.Invalid(nameof(dto.EventType), "Vælg en hændelse og en prioritet."), null);
        }

        if (dto.FailureThreshold is < MinThreshold or > MaxThreshold)
        {
            return (AlarmActionResultDto.Invalid(nameof(dto.FailureThreshold), $"Fejl i træk skal være mellem {MinThreshold} og {MaxThreshold}."), null);
        }

        if (dto.RecoveryThreshold is < MinThreshold or > MaxThreshold)
        {
            return (AlarmActionResultDto.Invalid(nameof(dto.RecoveryThreshold), $"Raske i træk skal være mellem {MinThreshold} og {MaxThreshold}."), null);
        }

        if (dto.EscalateAfterMinutes is < MinEscalateMinutes or > MaxEscalateMinutes)
        {
            return (AlarmActionResultDto.Invalid(nameof(dto.EscalateAfterMinutes),
                $"Eskalering skal være mellem {MinEscalateMinutes} og {MaxEscalateMinutes} minutter, eller tom for ingen eskalering."), null);
        }

        if (dto.EventType == AlarmEventType.CertificateExpiring)
        {
            if (dto.ThresholdDays is not (>= MinThresholdDays and <= MaxThresholdDays))
            {
                return (AlarmActionResultDto.Invalid(nameof(dto.ThresholdDays), $"Dage før udløb skal være mellem {MinThresholdDays} og {MaxThresholdDays}."), null);
            }
        }
        else
        {
            dto.ThresholdDays = null;
        }

        var (valid, invalid) = EmailListHelper.Parse(dto.Recipients);
        if (invalid.Count > 0)
        {
            return (AlarmActionResultDto.Invalid(nameof(dto.Recipients), $"Ugyldige e-mailadresser: {string.Join(", ", invalid.Take(5))}."), null);
        }

        if (valid.Count > MaxRecipients)
        {
            return (AlarmActionResultDto.Invalid(nameof(dto.Recipients), $"Højst {MaxRecipients} modtagere."), null);
        }

        dto.Recipients = EmailListHelper.Normalize(valid);
        if (dto.Recipients?.Length > AlarmRuleConfiguration.RecipientsLength)
        {
            return (AlarmActionResultDto.Invalid(nameof(dto.Recipients), $"Modtagerne må højst fylde {AlarmRuleConfiguration.RecipientsLength} tegn."), null);
        }

        if (dto.EventType == AlarmEventType.MonitoringNotRunning && dto.Scope != AlarmScope.All)
        {
            return (AlarmActionResultDto.Invalid(nameof(dto.Scope), "Overvågningen kører ikke gælder KeyMaster selv og har kun reglen for alle services."), null);
        }

        if (!isNew)
        {
            var existing = dto.ServiceId is { } id ? await serviceRepository.GetByIdAsync(id, cancellationToken) : null;
            return (null, existing);
        }

        return await ValidateScopeAsync(dto.Scope, dto.Environment, dto.ServiceId, cancellationToken);
    }

    private async Task<(AlarmActionResultDto? Invalid, ServiceDto? Service)> ValidateScopeAsync(
        AlarmScope scope, ServiceEnvironment? environment, Guid? serviceId, CancellationToken cancellationToken)
    {
        switch (scope)
        {
            case AlarmScope.All:
                return (null, null);
            case AlarmScope.Environment:
                return environment is { } env && Enum.IsDefined(env)
                    ? (null, null)
                    : (AlarmActionResultDto.Invalid("Environment", "Vælg et miljø."), null);
            case AlarmScope.Service:
                var service = serviceId is { } id ? await serviceRepository.GetByIdAsync(id, cancellationToken) : null;
                return service is null || service.Status == ServiceStatus.Archived
                    ? (AlarmActionResultDto.Invalid("ServiceId", "Vælg en service, der ikke er arkiveret."), null)
                    : (null, service);
            default:
                return (AlarmActionResultDto.Invalid("Scope", "Vælg hvad det gælder."), null);
        }
    }

    private static AlarmActionResult Map(SaveAlarmRuleResult result) => result switch
    {
        SaveAlarmRuleResult.NotFound => AlarmActionResult.NotFound,
        SaveAlarmRuleResult.Duplicate => AlarmActionResult.Duplicate,
        SaveAlarmRuleResult.Concurrency => AlarmActionResult.Concurrency,
        SaveAlarmRuleResult.Protected => AlarmActionResult.Protected,
        _ => AlarmActionResult.Success
    };

    /// <summary>Hvad en regel eller et vindue gælder, med ord.</summary>
    public static string ScopeText(AlarmScope scope, ServiceEnvironment? environment, string? serviceName, ServiceEnvironment? serviceEnvironment) => scope switch
    {
        AlarmScope.All => "Alle services",
        AlarmScope.Environment => $"Miljøet {environment?.GetDisplayName()}",
        _ => $"{serviceName} ({serviceEnvironment?.GetDisplayName()})"
    };

    private static AuditRecord RuleRecord(AlarmRuleDto rule, ServiceDto? service, string action, string? changes) => new()
    {
        Action = action,
        TargetType = AuditTargets.AlarmRule,
        TargetId = rule.Id.ToString(),
        TargetName = $"{rule.EventType.GetDisplayName()}: {ScopeText(rule.Scope, rule.Environment, rule.ServiceName, rule.ServiceEnvironment)}",
        ServiceId = rule.ServiceId,
        ServiceName = service?.Name ?? rule.ServiceName,
        Environment = (service?.Environment ?? rule.ServiceEnvironment)?.GetDisplayName(),
        Changes = changes
    };

    private static AuditRecord MaintenanceRecord(MaintenanceWindowDto window, ServiceDto? service, string action, string changes, string reason) => new()
    {
        Action = action,
        TargetType = AuditTargets.MaintenanceWindow,
        TargetId = window.Id.ToString(),
        TargetName = ScopeText(window.Scope, window.Environment, window.ServiceName ?? service?.Name, window.ServiceEnvironment ?? service?.Environment),
        ServiceId = window.ServiceId,
        ServiceName = service?.Name ?? window.ServiceName,
        Environment = (service?.Environment ?? window.ServiceEnvironment)?.GetDisplayName(),
        Reason = reason,
        Changes = changes
    };

    private static string? Minutes(int? minutes) => minutes is { } m ? $"{m} minutter" : null;

    private DateTime Now() => timeProvider.GetUtcNow().UtcDateTime;
}
