using System.Globalization;
using System.Text.Json;
using keymaster.Data.Configurations;
using keymaster.Data.Models;
using keymaster.Data.Seeds;
using keymaster.Extensions;
using keymaster.Infrastructure.Audit;
using keymaster.Infrastructure.Time;
using keymaster.Infrastructure.Workers;
using keymaster.Managers.Mail;
using keymaster.Managers.Mail.Dtos;
using keymaster.Managers.Notifications.Dtos;
using keymaster.Managers.Notifications.Interfaces;
using keymaster.Repositories.EmailTemplates.Interfaces;
using keymaster.Repositories.NotificationJobs.Dtos;
using keymaster.Repositories.NotificationJobs.Interfaces;
using keymaster.Repositories.NotificationProfiles.Dtos;
using keymaster.Repositories.NotificationProfiles.Interfaces;
using keymaster.Repositories.NotificationProfiles.Mappers;
using keymaster.Repositories.OutboxEvents.Dtos;
using keymaster.Repositories.OutboxEvents.Interfaces;
using keymaster.Repositories.RemoteKeys.Dtos;
using keymaster.Repositories.RemoteKeys.Interfaces;
using keymaster.Repositories.Services.Dtos;
using keymaster.Repositories.Services.Interfaces;

namespace keymaster.Managers.Notifications;

public class NotificationManager(
    INotificationProfileRepository notificationProfileRepository,
    IRemoteKeyRepository remoteKeyRepository,
    IServiceRepository serviceRepository,
    INotificationJobRepository notificationJobRepository,
    IEmailTemplateRepository emailTemplateRepository,
    IOutboxEventRepository outboxEventRepository,
    IAuditTrail auditTrail,
    MailSettings mailSettings,
    DisplayTimeZone displayTimeZone,
    TimeProvider timeProvider,
    ILogger<NotificationManager> logger) : INotificationManager
{
    /// <summary>Højst så mange adresser i Ekstra modtagere og Driftsteam.</summary>
    public const int MaxRecipients = 20;

    /// <summary>Så mange af nøglens seneste mails vises på siden Mailregler.</summary>
    public const int KeyMailsShown = 20;

    private static readonly char[] DaySeparators = [',', ';', ' ', '\n', '\r', '\t'];

    public async Task<NotificationRulesOverviewDto> GetOverviewAsync(ServiceAccessDto access, CancellationToken cancellationToken = default)
    {
        var profiles = await notificationProfileRepository.GetAllAsync(cancellationToken);
        var visible = access.AllServices ? null : (await serviceRepository.GetVisibleIdsAsync(access, cancellationToken)).ToHashSet();
        return new NotificationRulesOverviewDto
        {
            Global = Global(profiles.ToDictionary(x => x.ScopeKey)),
            Overrides = profiles
                .Where(x => x.Scope != NotificationProfileScope.Global)
                .Where(x => visible is null || (x.ScopeServiceId is { } serviceId && visible.Contains(serviceId)))
                .OrderBy(x => x.ScopeServiceName, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(x => x.Scope)
                .ThenBy(x => x.ScopeKeyName, StringComparer.CurrentCultureIgnoreCase)
                .ToList()
        };
    }

    public async Task<NotificationRuleViewDto?> GetRuleAsync(NotificationProfileScope scope, Guid? scopeId, CancellationToken cancellationToken = default)
    {
        var profiles = (await notificationProfileRepository.GetAllAsync(cancellationToken)).ToDictionary(x => x.ScopeKey);
        var global = Global(profiles);
        var view = new NotificationRuleViewDto { Scope = scope, ScopeId = scopeId, OperationsRecipients = Operations(global) };
        switch (scope)
        {
            case NotificationProfileScope.Global:
                view.Own = global;
                return view;
            case NotificationProfileScope.Service:
                if (scopeId is not { } serviceId || await serviceRepository.GetByIdAsync(serviceId, cancellationToken) is null)
                {
                    return null;
                }

                view.Own = profiles.GetValueOrDefault(NotificationProfileMapper.ScopeKey(scope, serviceId));
                view.Inherited = global;
                return view;
            default:
                var key = scopeId is { } keyId ? await GetKeyAsync(keyId, cancellationToken) : null;
                if (key is null)
                {
                    return null;
                }

                view.Own = profiles.GetValueOrDefault(NotificationProfileMapper.ScopeKey(scope, key.Id));
                view.Inherited = profiles.GetValueOrDefault(NotificationProfileMapper.ScopeKey(NotificationProfileScope.Service, key.ServiceId)) ?? global;
                return view;
        }
    }

    public async Task<NotificationRuleResultDto> SaveRuleAsync(
        NotificationProfileScope scope, Guid? scopeId, SaveNotificationRuleDto dto, Guid? expectedStamp, CancellationToken cancellationToken = default)
    {
        var target = await GetTargetAsync(scope, scopeId, cancellationToken);
        if (target is null)
        {
            return NotificationRuleResultDto.Of(NotificationRuleResult.NotFound);
        }

        var scopeKey = NotificationProfileMapper.ScopeKey(scope, scopeId);
        var current = await notificationProfileRepository.GetByScopeKeyAsync(scopeKey, cancellationToken);

        if (scope != NotificationProfileScope.Global && dto.Mode == NotificationRuleMode.Inherit)
        {
            if (current is null)
            {
                // Arvede allerede. Viste formularen en regel, har en anden slettet den imens.
                return NotificationRuleResultDto.Of(expectedStamp is null ? NotificationRuleResult.Success : NotificationRuleResult.Concurrency);
            }

            if (expectedStamp is null ||
                await notificationProfileRepository.DeleteAsync(scopeKey, expectedStamp.Value, cancellationToken) != SaveNotificationProfileResult.Success)
            {
                return NotificationRuleResultDto.Of(NotificationRuleResult.Concurrency);
            }

            await RecordAsync(target, AuditChanges.Describe(("Regeltilstand", ModeName(current), ModeName(null))), cancellationToken);
            await ScheduleExpiryAsync(target.ServiceId, cancellationToken);
            return NotificationRuleResultDto.Of(NotificationRuleResult.Success);
        }

        var (profile, error) = Validate(scope, dto);
        if (error is not null)
        {
            return error;
        }

        var (result, saved) = await notificationProfileRepository.SaveAsync(scope, scopeId, profile!, expectedStamp, cancellationToken);
        switch (result)
        {
            case SaveNotificationProfileResult.NotFound:
                return NotificationRuleResultDto.Of(NotificationRuleResult.NotFound);
            case SaveNotificationProfileResult.Concurrency:
                return NotificationRuleResultDto.Of(NotificationRuleResult.Concurrency);
        }

        await RecordAsync(target, DescribeChanges(scope, current, saved!), cancellationToken);
        await ScheduleExpiryAsync(target.ServiceId, cancellationToken);
        return NotificationRuleResultDto.Of(NotificationRuleResult.Success);
    }

    public async Task<KeyExpiryPlanDto?> GetKeyPlanAsync(Guid keyId, CancellationToken cancellationToken = default)
    {
        var key = await GetKeyAsync(keyId, cancellationToken);
        if (key is null)
        {
            return null;
        }

        var profiles = (await notificationProfileRepository.GetAllAsync(cancellationToken)).ToDictionary(x => x.ScopeKey);
        var rule = Resolve(profiles, key.ServiceId, key.Id);
        var operations = Operations(Global(profiles));
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var plan = new KeyExpiryPlanDto
        {
            KeyId = key.Id,
            ServiceId = key.ServiceId,
            ExpiresAt = key.ExpiresAt,
            RuleScope = rule.Scope,
            RuleEnabled = rule.Enabled,
            KeysStale = key.KeysStale,
            NoRemindersReason = NoRemindersReason(key, rule),
            Mails = (await notificationJobRepository.SearchAsync(
                new SearchNotificationJobsDto { RelatedId = key.Id, PageSize = KeyMailsShown }, cancellationToken)).Items
        };

        if (key.ExpiresAt is not { } expiresAt || !rule.Enabled)
        {
            return plan;
        }

        var current = ExpirySchedule.Current(expiresAt, rule.ReminderDays, rule.NotifyOnExpiry, now, displayTimeZone, mailSettings.ReminderTime);
        foreach (var step in ExpirySchedule.Steps(expiresAt, rule.ReminderDays, rule.NotifyOnExpiry, displayTimeZone, mailSettings.ReminderTime))
        {
            var escalated = NotificationRecipients.IsEscalated(rule, step);
            plan.Steps.Add(new KeyExpiryPlanStepDto
            {
                DaysBefore = step.DaysBefore,
                DueAt = step.DueAt,
                State = step == current ? KeyExpiryPlanStepState.Current
                    : step.DueAt <= now ? KeyExpiryPlanStepState.Passed
                    : KeyExpiryPlanStepState.Upcoming,
                Escalated = escalated,
                Recipients = KeyRecipients(rule, key, operations, escalated)
            });
        }

        return plan;
    }

    public async Task<ExpiryScheduleResultDto> ScheduleExpiryAsync(Guid? serviceId = null, CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var result = new ExpiryScheduleResultDto
        {
            Superseded = await notificationJobRepository.CancelStaleKeyRemindersAsync(now, cancellationToken)
        };

        var profiles = (await notificationProfileRepository.GetAllAsync(cancellationToken)).ToDictionary(x => x.ScopeKey);
        var operations = Operations(Global(profiles));

        // Kun nøgler, der kan have et aktuelt trin: udløb inden for det største antal dage og højst 7 dage siden.
        var keys = await remoteKeyRepository.GetNotificationTargetsAsync(new SearchKeyNotificationTargetsDto
        {
            ServiceId = serviceId,
            OnlyEligible = true,
            ExpiresFrom = now - ExpirySchedule.ExpiredGrace - TimeSpan.FromDays(1),
            ExpiresBefore = now + TimeSpan.FromDays(ExpirySchedule.MaxDays + 2)
        }, cancellationToken);

        foreach (var key in keys)
        {
            cancellationToken.ThrowIfCancellationRequested();
            result.Keys++;

            var rule = Resolve(profiles, key.ServiceId, key.Id);
            var step = rule.Enabled
                ? ExpirySchedule.Current(key.ExpiresAt!.Value, rule.ReminderDays, rule.NotifyOnExpiry, now, displayTimeZone, mailSettings.ReminderTime)
                : null;
            if (step is null)
            {
                continue;
            }

            var dedupKey = ExpirySchedule.DedupKey(key.Id, key.ExpiryRevision, step);
            result.Superseded += await notificationJobRepository.CancelEarlierKeyRemindersAsync(
                key.Id, key.ExpiryRevision, dedupKey, now, cancellationToken);

            var recipients = KeyRecipients(rule, key, operations, NotificationRecipients.IsEscalated(rule, step));
            if (recipients.Count == 0)
            {
                result.WithoutRecipients++;
                logger.LogWarning("No recipients for expiry reminder {Step} of key {KeyId}", step.Code, key.Id);
                continue;
            }

            var enqueued = await MailComposer.EnqueueAsync(new EnqueueMailDto
            {
                Type = step.IsExpiry ? EmailTemplateType.KeyExpired : EmailTemplateType.KeyExpiring,
                Source = NotificationSource.KeyExpiry,
                Recipients = recipients,
                Values = KeyValues(key, now),
                LinkPath = $"/ApiKeys/Details/{key.Id}",
                ServiceId = key.ServiceId,
                RelatedId = key.Id,
                ExpiryRevision = key.ExpiryRevision,
                DedupKey = dedupKey,
                DueAt = now
            }, emailTemplateRepository, notificationJobRepository, mailSettings, now, cancellationToken);
            result.Enqueued += enqueued.Enqueued;
            result.Duplicates += enqueued.Duplicates;
        }

        return result;
    }

    public async Task<OutboxDispatchResultDto> DispatchOutboxAsync(CancellationToken cancellationToken = default)
    {
        var result = new OutboxDispatchResultDto();
        var pending = await outboxEventRepository.GetPendingAsync(MailSettings.OutboxBatchSize, cancellationToken);
        if (pending.Count == 0)
        {
            return result;
        }

        var profiles = (await notificationProfileRepository.GetAllAsync(cancellationToken)).ToDictionary(x => x.ScopeKey);
        var operations = Operations(Global(profiles));
        foreach (var item in pending)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var now = timeProvider.GetUtcNow().UtcDateTime;
                var (note, enqueued) = item.Type is OutboxEventType.KeyRenewed or OutboxEventType.KeyRevoked
                    ? await KeyEventMailAsync(item, profiles, operations, now, cancellationToken)
                    : await IncidentMailAsync(item, operations, now, cancellationToken);
                await outboxEventRepository.MarkProcessedAsync(item.Id, now, note, cancellationToken);
                result.Processed++;
                result.Enqueued += enqueued;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                // Én hændelse, der fejler, må ikke stoppe de andre. Den prøves igen næste gang.
                result.Failed++;
                logger.LogError(exception, "Outbox event {OutboxEventId} of type {Type} could not be turned into mails", item.Id, item.Type);
            }
        }

        return result;
    }

    /// <summary>
    /// Den regel, der gælder for en nøgle: nøglens egen, ellers servicens, ellers den globale. Den mest specifikke gælder helt,
    /// også når den er slået fra.
    /// </summary>
    public static NotificationProfileDto Resolve(IReadOnlyDictionary<string, NotificationProfileDto> profiles, Guid serviceId, Guid keyId) =>
        profiles.GetValueOrDefault(NotificationProfileMapper.ScopeKey(NotificationProfileScope.Key, keyId))
        ?? profiles.GetValueOrDefault(NotificationProfileMapper.ScopeKey(NotificationProfileScope.Service, serviceId))
        ?? Global(profiles);

    /// <summary>Validerer og normaliserer en udfyldt regel. Fejlen har feltets navn i SaveNotificationRuleDto.</summary>
    public static (SaveNotificationProfileDto? Profile, NotificationRuleResultDto? Error) Validate(NotificationProfileScope scope, SaveNotificationRuleDto dto)
    {
        List<int> days = [];
        foreach (var part in (dto.ReminderDays ?? string.Empty).Split(DaySeparators, StringSplitOptions.RemoveEmptyEntries))
        {
            if (!int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out var day) ||
                day is < ExpirySchedule.MinDays or > ExpirySchedule.MaxDays)
            {
                return (null, NotificationRuleResultDto.Invalid(nameof(dto.ReminderDays),
                    $"Skriv dage før udløb som hele tal fra {ExpirySchedule.MinDays} til {ExpirySchedule.MaxDays} adskilt af komma, fx 30,14,7,1."));
            }

            days.Add(day);
        }

        days = [.. days.Distinct().OrderDescending()];
        if (days.Count > ExpirySchedule.MaxSteps)
        {
            return (null, NotificationRuleResultDto.Invalid(nameof(dto.ReminderDays), $"Der kan højst være {ExpirySchedule.MaxSteps} påmindelser."));
        }

        if (dto.EscalationDays is < ExpirySchedule.MinDays or > ExpirySchedule.MaxDays)
        {
            return (null, NotificationRuleResultDto.Invalid(nameof(dto.EscalationDays),
                $"Eskaleringen skal være fra {ExpirySchedule.MinDays} til {ExpirySchedule.MaxDays} dage før udløb. Lad feltet stå tomt for kun at eskalere ved udløb."));
        }

        var (extra, extraError) = Recipients(dto.ExtraRecipients, nameof(dto.ExtraRecipients));
        if (extraError is not null)
        {
            return (null, extraError);
        }

        string? operations = null;
        if (scope == NotificationProfileScope.Global)
        {
            (operations, var operationsError) = Recipients(dto.OperationsRecipients, nameof(dto.OperationsRecipients));
            if (operationsError is not null)
            {
                return (null, operationsError);
            }
        }

        return (new SaveNotificationProfileDto
        {
            Enabled = scope == NotificationProfileScope.Global || dto.Mode != NotificationRuleMode.Disabled,
            ReminderDays = days,
            NotifyOnExpiry = dto.NotifyOnExpiry,
            NotifyOnRenewal = dto.NotifyOnRenewal,
            NotifyOnRevocation = dto.NotifyOnRevocation,
            NotifyOwner = dto.NotifyOwner,
            NotifySecondary = dto.NotifySecondary,
            NotifyServiceOwner = dto.NotifyServiceOwner,
            NotifyOperations = dto.NotifyOperations,
            EscalationDays = dto.EscalationDays,
            ExtraRecipients = extra,
            OperationsRecipients = operations
        }, null);
    }

    /// <summary>Driftsteamets adresser fra den globale regel.</summary>
    public static List<string> Operations(NotificationProfileDto global) =>
        EmailListHelper.Parse(global.OperationsRecipients).Valid;

    private static NotificationProfileDto Global(IReadOnlyDictionary<string, NotificationProfileDto> profiles) =>
        profiles.GetValueOrDefault(NotificationProfileSeeder.GlobalScopeKey)
        ?? throw new InvalidOperationException("Den globale mailregel mangler. Den seedes ved opstart.");

    private static (string? Normalized, NotificationRuleResultDto? Error) Recipients(string? text, string field)
    {
        var (valid, invalid) = EmailListHelper.Parse(text);
        if (invalid.Count > 0)
        {
            return (null, NotificationRuleResultDto.Invalid(field, $"Ugyldige e-mailadresser: {string.Join(", ", invalid.Take(5))}."));
        }

        if (valid.Count > MaxRecipients)
        {
            return (null, NotificationRuleResultDto.Invalid(field, $"Der kan højst være {MaxRecipients} adresser."));
        }

        var normalized = EmailListHelper.Normalize(valid);
        return normalized is { Length: > NotificationProfileConfiguration.RecipientsLength }
            ? (null, NotificationRuleResultDto.Invalid(field, $"Adresserne må højst fylde {NotificationProfileConfiguration.RecipientsLength} tegn."))
            : (normalized, null);
    }

    /// <summary>Modtagerne af en påmindelse. Fejler synkroniseringen, får driftsteamet den også.</summary>
    private static List<string> KeyRecipients(NotificationProfileDto rule, KeyNotificationTargetDto key, List<string> operations, bool escalated)
    {
        var recipients = NotificationRecipients.ForKey(rule, key, operations, escalated);
        return key.KeysStale ? NotificationRecipients.Distinct(recipients.Concat(operations)) : recipients;
    }

    private static string? NoRemindersReason(KeyNotificationTargetDto key, NotificationProfileDto rule) => key switch
    {
        { State: RemoteKeyState.Removed } => "Nøglen er fjernet fra servicen.",
        { RevokedAt: not null } => "Nøglen er tilbagekaldt.",
        { IsActive: false } => "Nøglen er deaktiveret.",
        { ExpiresAt: null } => "Nøglen har intet udløb, så der sendes ingen påmindelser.",
        { ServiceStatus: not (ServiceStatus.Active or ServiceStatus.Paused) } => $"Servicen er {key.ServiceStatus.GetDisplayName().ToLowerInvariant()}.",
        _ when !rule.Enabled => "Mailreglen er slået fra.",
        _ when rule.ReminderDays.Count == 0 && !rule.NotifyOnExpiry => "Mailreglen sender ingen påmindelser og ingen mail ved udløb.",
        _ => null
    };

    private Dictionary<string, string?> KeyValues(KeyNotificationTargetDto key, DateTime now)
    {
        var validThrough = displayTimeZone.ValidThrough(key.ExpiresAt);
        return new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["service"] = key.ServiceName,
            ["environment"] = key.ServiceEnvironment.GetDisplayName(),
            ["keyName"] = key.Name,
            ["consumer"] = key.ConsumerName,
            ["owner"] = key.ConsumerOwnerName ?? key.ContactName ?? key.OwnerEmail ?? key.ConsumerPrimaryEmail,
            ["expiryDate"] = validThrough?.ToString(DisplayTimeZone.DateFormat, CultureInfo.InvariantCulture) ?? "Intet udløb",
            ["daysRemaining"] = key.ExpiresAt is { } expiresAt
                ? ExpirySchedule.DaysRemaining(expiresAt, now, displayTimeZone).ToString(CultureInfo.InvariantCulture)
                : null,
            ["syncNote"] = SyncNote(key)
        };
    }

    private string SyncNote(KeyNotificationTargetDto key) => key switch
    {
        { KeysStale: true, KeysSyncedAt: { } syncedAt } =>
            $"Synkroniseringen med servicen fejler. Udløbsdatoen er den sidst kendte fra {displayTimeZone.Format(syncedAt)}.",
        { KeysStale: true } => "Synkroniseringen med servicen fejler. Udløbsdatoen er den sidst kendte.",
        { KeysSyncedAt: { } syncedAt } => $"Udløbsdatoen er hentet fra servicen {displayTimeZone.Format(syncedAt)}.",
        _ => "Udløbsdatoen er KeyMasters seneste oplysning."
    };

    private async Task<(string Note, int Enqueued)> KeyEventMailAsync(
        PendingOutboxEventDto item, IReadOnlyDictionary<string, NotificationProfileDto> profiles, List<string> operations, DateTime now,
        CancellationToken cancellationToken)
    {
        var key = item.RelatedId is { } keyId ? await GetKeyAsync(keyId, cancellationToken) : null;
        if (key is null)
        {
            return ("Ingen mail: nøglen findes ikke længere.", 0);
        }

        var rule = Resolve(profiles, key.ServiceId, key.Id);
        var renewed = item.Type == OutboxEventType.KeyRenewed;
        if (!rule.Enabled || (renewed ? !rule.NotifyOnRenewal : !rule.NotifyOnRevocation))
        {
            return (renewed ? "Ingen mail: mailreglen sender ikke ved fornyelse." : "Ingen mail: mailreglen sender ikke ved tilbagekaldelse.", 0);
        }

        var recipients = KeyRecipients(rule, key, operations, escalated: false);
        if (recipients.Count == 0)
        {
            return (NoRecipientsNote, 0);
        }

        var result = await MailComposer.EnqueueAsync(new EnqueueMailDto
        {
            Type = renewed ? EmailTemplateType.KeyRenewed : EmailTemplateType.KeyRevoked,
            Source = NotificationSource.KeyEvent,
            Recipients = recipients,
            Values = KeyValues(key, now),
            LinkPath = $"/ApiKeys/Details/{key.Id}",
            ServiceId = key.ServiceId,
            RelatedId = key.Id,
            DedupKey = item.DedupKey,
            DueAt = now
        }, emailTemplateRepository, notificationJobRepository, mailSettings, now, cancellationToken);
        return (EnqueuedNote(result, recipients.Count), result.Enqueued);
    }

    private async Task<(string Note, int Enqueued)> IncidentMailAsync(
        PendingOutboxEventDto item, List<string> operations, DateTime now, CancellationToken cancellationToken)
    {
        var payload = IncidentPayload.Parse(item.Payload);
        var recipients = NotificationRecipients.ForIncident(payload.Recipients, item.ServiceOwnerEmail, operations);
        if (recipients.Count == 0)
        {
            return (NoRecipientsNote, 0);
        }

        var type = item.Type switch
        {
            OutboxEventType.IncidentOpened => EmailTemplateType.IncidentOpened,
            OutboxEventType.IncidentEscalated => EmailTemplateType.IncidentEscalated,
            _ => EmailTemplateType.IncidentResolved
        };
        var status = item.IncidentStatus ?? (item.Type == OutboxEventType.IncidentResolved ? IncidentStatus.Resolved : IncidentStatus.Open);
        var result = await MailComposer.EnqueueAsync(new EnqueueMailDto
        {
            Type = type,
            Source = NotificationSource.Incident,
            Recipients = recipients,
            Values = new Dictionary<string, string?>(StringComparer.Ordinal)
            {
                ["incidentNumber"] = item.IncidentNumber is { } number ? $"I-{number}" : null,
                ["title"] = payload.Title,
                ["priority"] = Enum.TryParse<AlarmPriority>(payload.Priority, out var priority) ? priority.GetDisplayName() : payload.Priority,
                ["status"] = status.GetDisplayName(),
                ["service"] = item.ServiceName ?? "KeyMaster",
                ["environment"] = item.ServiceEnvironment?.GetDisplayName(),
                ["endpoints"] = item.IncidentInterfaces.Count == 0 ? null : string.Join(", ", item.IncidentInterfaces.Select(x => x.GetDisplayName())),
                ["occurredAt"] = displayTimeZone.Format(item.IncidentOpenedAt ?? item.OccurredAt)
            },
            LinkPath = item.IncidentId is { } incidentId ? $"/Alarms/Details/{incidentId}" : null,
            ServiceId = item.ServiceId,
            RelatedId = item.IncidentId,
            DedupKey = item.DedupKey,
            DueAt = now
        }, emailTemplateRepository, notificationJobRepository, mailSettings, now, cancellationToken);
        return (EnqueuedNote(result, recipients.Count), result.Enqueued);
    }

    private const string NoRecipientsNote =
        "Ingen mail: ingen modtagere. Sæt modtagere på alarmreglen, en ansvarlig på servicen eller driftsteamet under Notifikationer → Regler.";

    private static string EnqueuedNote(EnqueueMailResultDto result, int recipients) => result switch
    {
        { Enqueued: 0, Duplicates: > 0 } => "Mailen lå allerede i køen til alle modtagere.",
        { Enqueued: 1 } => $"1 mail lagt i kø ({recipients} {(recipients == 1 ? "modtager" : "modtagere")}).",
        _ => $"{result.Enqueued} mails lagt i kø ({recipients} modtagere)."
    };

    private async Task<KeyNotificationTargetDto?> GetKeyAsync(Guid keyId, CancellationToken cancellationToken) =>
        (await remoteKeyRepository.GetNotificationTargetsAsync(new SearchKeyNotificationTargetsDto { KeyId = keyId }, cancellationToken)).FirstOrDefault();

    private sealed record RuleTarget(NotificationProfileScope Scope, string ScopeKey, Guid? ServiceId, string? ServiceName, string? Environment, string Name);

    private async Task<RuleTarget?> GetTargetAsync(NotificationProfileScope scope, Guid? scopeId, CancellationToken cancellationToken)
    {
        switch (scope)
        {
            case NotificationProfileScope.Global:
                return new RuleTarget(scope, NotificationProfileMapper.ScopeKey(scope, null), null, null, null, "Standard for alle nøgler");
            case NotificationProfileScope.Service:
                var service = scopeId is { } serviceId ? await serviceRepository.GetByIdAsync(serviceId, cancellationToken) : null;
                return service is null
                    ? null
                    : new RuleTarget(scope, NotificationProfileMapper.ScopeKey(scope, service.Id), service.Id, service.Name,
                        service.Environment.GetDisplayName(), $"{service.Name} ({service.Environment.GetDisplayName()})");
            default:
                var key = scopeId is { } keyId ? await GetKeyAsync(keyId, cancellationToken) : null;
                return key is null
                    ? null
                    : new RuleTarget(scope, NotificationProfileMapper.ScopeKey(scope, key.Id), key.ServiceId, key.ServiceName,
                        key.ServiceEnvironment.GetDisplayName(), $"Nøglen {key.Name}");
        }
    }

    private Task RecordAsync(RuleTarget target, string? changes, CancellationToken cancellationToken) =>
        auditTrail.RecordAsync(new AuditRecord
        {
            Action = AuditActions.NotificationRuleUpdated,
            TargetType = AuditTargets.NotificationRule,
            TargetId = target.ScopeKey,
            TargetName = target.Name,
            ServiceId = target.ServiceId,
            ServiceName = target.ServiceName,
            Environment = target.Environment,
            Changes = changes
        }, cancellationToken);

    private static string ModeName(NotificationProfileDto? profile) =>
        (profile is null ? NotificationRuleMode.Inherit : profile.Enabled ? NotificationRuleMode.Override : NotificationRuleMode.Disabled).GetDisplayName();

    private static string? DescribeChanges(NotificationProfileScope scope, NotificationProfileDto? before, NotificationProfileDto after)
    {
        static string Days(NotificationProfileDto? p) => p is null ? string.Empty : p.ReminderDays.Count == 0 ? "Ingen" : NotificationProfileMapper.FormatDays(p.ReminderDays);
        static string? YesNo(NotificationProfileDto? p, Func<NotificationProfileDto, bool> field) => p is null ? null : AuditChanges.YesNo(field(p));
        static string? Escalation(NotificationProfileDto? p) => p is null ? null : p.EscalationDays is { } days ? $"{days} dage før udløb" : "Ved udløb";

        List<(string Field, string? Before, string? After)> fields = [];
        if (scope != NotificationProfileScope.Global)
        {
            fields.Add(("Regeltilstand", ModeName(before), ModeName(after)));
        }

        fields.AddRange(
        [
            ("Påmindelser", Days(before), Days(after)),
            ("Ved udløb", YesNo(before, x => x.NotifyOnExpiry), YesNo(after, x => x.NotifyOnExpiry)),
            ("Ved fornyelse", YesNo(before, x => x.NotifyOnRenewal), YesNo(after, x => x.NotifyOnRenewal)),
            ("Ved tilbagekaldelse", YesNo(before, x => x.NotifyOnRevocation), YesNo(after, x => x.NotifyOnRevocation)),
            ("Nøglens ejer", YesNo(before, x => x.NotifyOwner), YesNo(after, x => x.NotifyOwner)),
            ("Sekundær ansvarlig", YesNo(before, x => x.NotifySecondary), YesNo(after, x => x.NotifySecondary)),
            ("Serviceansvarlig", YesNo(before, x => x.NotifyServiceOwner), YesNo(after, x => x.NotifyServiceOwner)),
            ("Driftsteam", YesNo(before, x => x.NotifyOperations), YesNo(after, x => x.NotifyOperations)),
            ("Eskalering", Escalation(before), Escalation(after)),
            ("Ekstra modtagere", before?.ExtraRecipients, after.ExtraRecipients)
        ]);

        if (scope == NotificationProfileScope.Global)
        {
            fields.Add(("Driftsteamets adresser", before?.OperationsRecipients, after.OperationsRecipients));
        }

        return AuditChanges.Describe([.. fields]);
    }

    /// <summary>Det fra outbox-hændelsens JSON, mailen bruger (se IncidentRules.Payload).</summary>
    private sealed record IncidentPayload(string? Title, string? Priority, string? Recipients)
    {
        public static IncidentPayload Parse(string json)
        {
            try
            {
                using var document = JsonDocument.Parse(json);
                var root = document.RootElement;
                return new IncidentPayload(Text(root, "title"), Text(root, "priority"), Text(root, "recipients"));
            }
            catch (JsonException)
            {
                return new IncidentPayload(null, null, null);
            }
        }

        private static string? Text(JsonElement root, string name) =>
            root.ValueKind == JsonValueKind.Object && root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
    }
}
