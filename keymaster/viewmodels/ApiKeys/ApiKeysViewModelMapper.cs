using System.Globalization;
using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Time;
using keymaster.Managers.Keys.Dtos;
using keymaster.Managers.Notifications.Dtos;
using keymaster.Repositories.KeyMetadataEntries.Dtos;
using keymaster.Repositories.RemoteKeys.Dtos;
using keymaster.Repositories.Services.Dtos;
using keymaster.Services.KeyController;
using keymaster.ViewModels.Notifications;
using keymaster.ViewModels.Services;
using keymaster.ViewModels.Shared;

namespace keymaster.ViewModels.ApiKeys;

public static class ApiKeysViewModelMapper
{
    /// <summary>Nøgler, der udløber inden for så mange dage, vises med gul farve.</summary>
    public const int ExpiresSoonDays = 14;

    public const string PermissionsNotSupported = "N/A";

    /// <summary>Valgene i filteret Udløber inden for (dage). Dashboardets vindue bruger de samme.</summary>
    public static readonly int[] ExpiresWithinChoices = [7, 14, 30, 60, 90];

    /// <summary>Et gyldigt valg i filteret Udløber inden for, ellers null.</summary>
    public static int? NormalizeExpiresWithin(int? days) => days is { } value && ExpiresWithinChoices.Contains(value) ? value : null;

    public static SearchRemoteKeysDto ToSearchRemoteKeysDto(
        string? q, Guid? serviceId, Guid? consumerId, KeyStatus? status, int page, int pageSize, ServiceAccessDto access, DateTime now,
        int? expiresWithin = null) => new()
    {
        Text = string.IsNullOrWhiteSpace(q) ? null : q.Trim(),
        ServiceId = serviceId,
        ConsumerId = consumerId,
        Status = status,
        ExpiresBefore = NormalizeExpiresWithin(expiresWithin) is { } days ? now.AddDays(days) : null,
        Page = Math.Max(1, page),
        PageSize = pageSize,
        Access = access,
        Now = now
    };

    public static IndexApiKeysViewModel ToIndexApiKeysViewModel(
        this KeyListDto list, SearchRemoteKeysDto search, KeyFormOptionsDto options, bool canManage, DisplayTimeZone timeZone) => new()
    {
        Q = search.Text,
        ServiceId = search.ServiceId,
        ConsumerId = search.ConsumerId,
        Status = search.Status,
        ExpiresWithin = search.ExpiresBefore is { } before ? (int)Math.Round((before - search.Now).TotalDays) : null,
        ExpiresWithinOptions = [.. ExpiresWithinChoices.Select(x => Option(
            x.ToString(CultureInfo.InvariantCulture), $"{x} dage", search.ExpiresBefore is { } b && (int)Math.Round((b - search.Now).TotalDays) == x))],
        ServiceOptions = [.. options.Services.Select(x => Option(x.Id.ToString(), ServiceText(x.Name, x.Environment), x.Id == search.ServiceId))],
        ConsumerOptions = [.. options.Consumers.Select(x => Option(x.Id.ToString(), x.Name, x.Id == search.ConsumerId))],
        StatusOptions = [.. Enum.GetValues<KeyStatus>().Select(x => Option(x.ToString(), x.GetDisplayName(), x == search.Status))],
        Items = [.. list.Keys.Items.Select(x => x.ToApiKeyListItemViewModel(timeZone, search.Now))],
        PendingCreates = [.. list.PendingCreates.Select(ToPendingCreateViewModel)],
        Page = list.Keys.Page,
        PageSize = list.Keys.PageSize,
        TotalCount = list.Keys.TotalCount,
        CanManage = canManage,
        HasAnyAccess = search.Access.AllServices || search.Access.Environments.Count > 0 || search.Access.ServiceIds.Count > 0
    };

    public static ApiKeyListItemViewModel ToApiKeyListItemViewModel(this RemoteKeyListItemDto dto, DisplayTimeZone timeZone, DateTime now) => new()
    {
        Id = dto.Id,
        Name = dto.Name,
        KeyPreview = dto.KeyPreview,
        ServiceId = dto.ServiceId,
        ServiceName = dto.ServiceName,
        EnvironmentText = dto.ServiceEnvironment.GetDisplayName(),
        ConsumerId = dto.ConsumerId,
        ConsumerName = dto.ConsumerName,
        OwnerName = dto.ContactName,
        ExpiryText = ExpiryText(dto.ExpiresAt, timeZone),
        ExpiryTone = dto.Status is KeyStatus.Removed or KeyStatus.Revoked ? null : ExpiryTone(dto.ExpiresAt, now),
        StatusText = dto.Status.GetDisplayName(),
        StatusTone = StatusTone(dto.Status),
        StatusDescription = dto.Status.GetDisplayDescription(),
        IsSystemKey = dto.IsSystemKey
    };

    public static PendingCreateViewModel ToPendingCreateViewModel(this PendingKeyCreateDto dto) => new()
    {
        ServiceId = dto.ServiceId,
        ServiceText = ServiceText(dto.ServiceName, dto.ServiceEnvironment),
        Name = dto.Name,
        PendingSince = dto.PendingSince,
        ConsumerName = dto.ConsumerName
    };

    public static ServiceApiKeysViewModel ToServiceApiKeysViewModel(
        this ServiceDto service, KeyListDto list, bool canManage, bool isAdministrator, DisplayTimeZone timeZone, DateTime now) => new()
    {
        Header = service.ToServiceHeaderViewModel(),
        Items = [.. list.Keys.Items.Select(x => x.ToApiKeyListItemViewModel(timeZone, now))],
        PendingCreates = [.. list.PendingCreates.Select(ToPendingCreateViewModel)],
        Page = list.Keys.Page,
        PageSize = list.Keys.PageSize,
        TotalCount = list.Keys.TotalCount,
        KeysSyncedAt = service.KeysSyncedAt,
        KeysSyncAttemptedAt = service.KeysSyncAttemptedAt,
        IsStale = service.KeysStale,
        CanManage = canManage,
        CreateUnavailableReason = CreateUnavailableReason(service),
        CanCreateMonitorKey = isAdministrator && CreateUnavailableReason(service) is null,
        HasMonitorKey = service.CredentialFor(ServiceCredentialPurpose.Monitor) is not null,
        MonitorKeyIsSystemKey = list.Keys.Items.Any(x => x.IsSystemKey)
    };

    /// <summary>Hvorfor der ikke kan oprettes nøgler på servicen, eller null.</summary>
    public static string? CreateUnavailableReason(ServiceDto service)
    {
        if (service.Status != ServiceStatus.Active)
        {
            return service.Status switch
            {
                ServiceStatus.Draft => "Servicen er en kladde. Test Master Key på fanen KeyController, før der oprettes nøgler.",
                ServiceStatus.Paused => "Servicen er pauset. Genoptag den, før der oprettes nøgler.",
                _ => "Servicen er arkiveret."
            };
        }

        var contract = KeyControllerContract.Find(service.ContractVersion);
        return contract is null
            ? $"KeyMaster kender ikke servicens kontrakt ({service.ContractVersion}), så nøglerne kan kun ses."
            : contract.Supports(KeyControllerCapability.CreateKey)
                ? null
                : $"Servicens kontrakt ({contract.DisplayName}) understøtter ikke oprettelse af nøgler.";
    }

    public static CreateApiKeysViewModel ToCreateApiKeysViewModel(
        this KeyFormOptionsDto options, Guid? serviceId, DisplayTimeZone timeZone, DateTime now)
    {
        // En service, brugeren ikke har adgang til (eller som er arkiveret), vælges ikke på forhånd.
        var known = serviceId is not null && options.Services.Any(x => x.Id == serviceId);
        var model = new CreateApiKeysViewModel { ServiceId = known ? serviceId : null, FromService = known };
        model.FillOptions(options, timeZone, now);
        return model;
    }

    /// <summary>Valglisterne igen, når en POST fejler og formularen vises igen.</summary>
    public static void FillOptions(this CreateApiKeysViewModel model, KeyFormOptionsDto options, DisplayTimeZone timeZone, DateTime now)
    {
        model.ServiceOptions = [.. options.Services.Select(x => new OptionViewModel
        {
            Value = x.Id.ToString(),
            Text = x.Status == ServiceStatus.Active
                ? ServiceText(x.Name, x.Environment)
                : $"{ServiceText(x.Name, x.Environment)}: {x.Status.GetDisplayName().ToLowerInvariant()}",
            Selected = x.Id == model.ServiceId,
            Disabled = x.Status != ServiceStatus.Active
        })];
        model.FillOptions(options.Consumers, timeZone, now);
    }

    public static void FillOptions(
        this KeyFormViewModel model, IEnumerable<Repositories.Consumers.Dtos.ConsumerDto> consumers, DisplayTimeZone timeZone, DateTime now)
    {
        model.ConsumerOptions = [.. consumers.Select(x => Option(x.Id.ToString(), x.Name, x.Id == model.ConsumerId))];
        model.MinDate = MinDate(timeZone, now);
    }

    public static CreateKeyDto ToCreateKeyDto(this CreateApiKeysViewModel model, DisplayTimeZone timeZone) => new()
    {
        ServiceId = model.ServiceId!.Value,
        Name = model.Name,
        OwnerName = model.OwnerName,
        Purpose = model.Purpose,
        ExpiresAt = model.ValidThrough is { } date ? timeZone.EndOfDayUtc(date) : null,
        ConsumerId = model.ConsumerId,
        OwnerEmail = model.OwnerEmail,
        SecondaryEmail = model.SecondaryEmail,
        Notes = model.Notes
    };

    public static KeyFieldsDto ToKeyFieldsDto(this KeyFormViewModel model, DisplayTimeZone timeZone) => new()
    {
        Name = model.Name,
        OwnerName = model.OwnerName,
        Purpose = model.Purpose,
        ExpiresAt = model.ValidThrough is { } date ? timeZone.EndOfDayUtc(date) : null,
        ConsumerId = model.ConsumerId,
        OwnerEmail = model.OwnerEmail,
        SecondaryEmail = model.SecondaryEmail,
        Notes = model.Notes
    };

    public static EditApiKeysViewModel ToEditApiKeysViewModel(
        this KeyDetailsDto details, KeyFormOptionsDto options, DisplayTimeZone timeZone, DateTime now)
    {
        var model = new EditApiKeysViewModel
        {
            Id = details.Key.Id,
            ExpectedVersion = Version(details.Key),
            Name = details.Key.Name,
            OwnerName = details.Key.ContactName,
            Purpose = details.Key.ContactNote,
            ValidThrough = timeZone.ValidThrough(details.Key.ExpiresAt),
            ConsumerId = details.Metadata?.ConsumerId,
            OwnerEmail = details.Metadata?.OwnerEmail,
            SecondaryEmail = details.Metadata?.SecondaryEmail,
            Notes = details.Metadata?.Notes
        };
        model.FillHeader(details, options, timeZone, now);
        return model;
    }

    /// <summary>De viste oplysninger og valglister igen, når en POST fejler.</summary>
    public static void FillHeader(this EditApiKeysViewModel model, KeyDetailsDto details, KeyFormOptionsDto options, DisplayTimeZone timeZone, DateTime now)
    {
        model.ServiceText = ServiceText(details.Service.Name, details.Service.Environment);
        model.KeyPreview = details.Key.KeyPreview;
        model.RemoteBlockedReason = details.Supports(KeyControllerCapability.UpdateKey) ? null : details.BlockedReason ?? "Servicens kontrakt understøtter ikke ændring af nøgler.";
        model.FillOptions(options.Consumers, timeZone, now);
    }

    public static DetailsApiKeysViewModel ToDetailsApiKeysViewModel(
        this KeyDetailsDto details, bool canManage, bool canSync, DisplayTimeZone timeZone, DateTime now)
    {
        var key = details.Key;
        var metadata = details.Metadata;
        var status = details.Status;
        var active = status is KeyStatus.Active or KeyStatus.Expired;
        return new DetailsApiKeysViewModel
        {
            Id = key.Id,
            ExpectedVersion = Version(key),
            Name = key.Name,
            KeyPreview = key.KeyPreview,
            RemoteId = key.RemoteId,
            ServiceId = details.Service.Id,
            ServiceName = details.Service.Name,
            EnvironmentText = details.Service.Environment.GetDisplayName(),
            ConsumerId = metadata?.ConsumerId,
            ConsumerName = metadata?.ConsumerName,
            OwnerName = key.ContactName,
            Purpose = key.ContactNote,
            OwnerEmail = metadata?.OwnerEmail,
            SecondaryEmail = metadata?.SecondaryEmail,
            Notes = metadata?.Notes,
            ExpiryText = ExpiryText(key.ExpiresAt, timeZone),
            ExpiryTone = status is KeyStatus.Removed or KeyStatus.Revoked ? null : ExpiryTone(key.ExpiresAt, now),
            StatusText = status.GetDisplayName(),
            StatusTone = StatusTone(status),
            StatusDescription = status.GetDisplayDescription(),
            IsActive = key.IsActive,
            IsSystemKey = metadata?.IsSystemKey == true,
            RemoteCreatedAt = key.RemoteCreatedAt,
            RemoteUpdatedAt = key.RemoteUpdatedAt,
            RolledOverAt = key.RolledOverAt,
            LastSeenAt = key.LastSeenAt,
            RemovedAt = key.RemovedAt,
            RevokedAt = metadata?.RevokedAt,
            OutcomeNote = metadata?.OutcomeNote,
            PendingRollover = metadata?.PendingOperation == KeyPendingOperation.Rollover,
            ContractText = details.Contract?.DisplayName ?? $"Ukendt ({details.Service.ContractVersion})",
            PermissionsText = PermissionsText(details.Contract),
            BlockedReason = details.BlockedReason,
            CanManage = canManage,
            CanEdit = canManage && details.Service.Status != ServiceStatus.Archived && status != KeyStatus.Revoked,
            CanRenew = canManage && details.Supports(KeyControllerCapability.UpdateKey),
            CanDeactivate = canManage && details.Supports(KeyControllerCapability.UpdateKey) && key.IsActive && active,
            CanReactivate = canManage && details.Supports(KeyControllerCapability.UpdateKey) && !key.IsActive,
            CanRotate = canManage && details.Supports(KeyControllerCapability.RolloverKey),
            CanRevoke = canManage && details.Supports(KeyControllerCapability.DeleteKey),
            CanSync = canSync && details.Service.Status == ServiceStatus.Active
        };
    }

    public static RenewApiKeysViewModel ToRenewApiKeysViewModel(this KeyDetailsDto details, DisplayTimeZone timeZone, DateTime now) => new()
    {
        Id = details.Key.Id,
        ExpectedVersion = Version(details.Key),
        KeyName = details.Key.Name,
        ServiceText = ServiceText(details.Service.Name, details.Service.Environment),
        CurrentExpiryText = ExpiryText(details.Key.ExpiresAt, timeZone),
        MinDate = MinDate(timeZone, now)
    };

    /// <summary>De viste oplysninger igen, når en POST fejler. Datoen fra formularen bevares.</summary>
    public static void FillHeader(this RenewApiKeysViewModel model, KeyDetailsDto details, DisplayTimeZone timeZone, DateTime now)
    {
        var fresh = details.ToRenewApiKeysViewModel(timeZone, now);
        model.KeyName = fresh.KeyName;
        model.ServiceText = fresh.ServiceText;
        model.CurrentExpiryText = fresh.CurrentExpiryText;
        model.MinDate = fresh.MinDate;
    }

    public static MailRulesApiKeysViewModel ToMailRulesApiKeysViewModel(
        this KeyDetailsDto details, KeyExpiryPlanDto plan, NotificationRuleFormViewModel form, bool canOpenMails, DisplayTimeZone timeZone) => new()
    {
        Id = details.Key.Id,
        KeyName = details.Key.Name,
        ServiceText = ServiceText(details.Service.Name, details.Service.Environment),
        ExpiryText = ExpiryText(details.Key.ExpiresAt, timeZone),
        Form = form,
        RuleText = plan.RuleScope switch
        {
            NotificationProfileScope.Key => "Nøglens egen regel",
            NotificationProfileScope.Service => "Servicens regel",
            _ => "Standarden for alle nøgler"
        } + (plan.RuleEnabled ? string.Empty : " (slået fra)"),
        NoRemindersReason = plan.NoRemindersReason,
        KeysStale = plan.KeysStale,
        IsClosed = IsMailRulesClosed(details),
        CanOpenMails = canOpenMails,
        Steps = plan.Steps.Select(step => new KeyMailStepViewModel
        {
            Label = step.DaysBefore switch
            {
                null => "Ved udløb",
                1 => "1 dag før",
                var days => $"{days} dage før"
            },
            DueAt = step.DueAt,
            StateText = step.State.GetDisplayName(),
            StateTone = step.State == KeyExpiryPlanStepState.Current ? "blue" : "gray",
            Escalated = step.Escalated,
            RecipientsText = step.Recipients.Count == 0 ? "Ingen modtagere" : string.Join(", ", step.Recipients)
        }).ToList(),
        Mails = plan.Mails.Select(job => new KeyMailViewModel
        {
            Id = job.Id,
            Subject = job.Subject,
            Recipient = job.Recipient,
            TypeText = job.TemplateType.GetDisplayName(),
            StateText = job.State.GetDisplayName(),
            StateTone = NotificationsViewModelMapper.StateTone(job.State),
            DueAt = job.DueAt,
            SentAt = job.SentAt
        }).ToList()
    };

    /// <summary>En fjernet eller tilbagekaldt nøgle får ingen mails, så dens regel kan ikke ændres.</summary>
    public static bool IsMailRulesClosed(KeyDetailsDto details) =>
        details.Key.State == RemoteKeyState.Removed || details.Metadata?.RevokedAt is not null;

    public static T ToKeyConfirmationViewModel<T>(this KeyDetailsDto details) where T : KeyConfirmationViewModel, new()
    {
        var model = new T { Id = details.Key.Id, ExpectedVersion = Version(details.Key) };
        model.FillHeader(details);
        return model;
    }

    /// <summary>De viste oplysninger igen, når en POST fejler. Begrundelsen bevares.</summary>
    public static void FillHeader(this KeyConfirmationViewModel model, KeyDetailsDto details)
    {
        model.KeyName = details.Key.Name;
        model.KeyPreview = details.Key.KeyPreview;
        model.ServiceText = ServiceText(details.Service.Name, details.Service.Environment);
        model.ConsumerName = details.Metadata?.ConsumerName;
        model.StatusText = details.Status.GetDisplayName();
        model.StatusTone = StatusTone(details.Status);
        model.IsSystemKey = details.Metadata?.IsSystemKey == true;
    }

    public static IssuedApiKeysViewModel ToIssuedApiKeysViewModel(this Infrastructure.Secrets.OneTimeSecret? secret) => secret is null
        ? new IssuedApiKeysViewModel()
        : new IssuedApiKeysViewModel
        {
            Secret = secret.Value,
            KeyId = secret.KeyId,
            KeyName = secret.KeyName,
            ServiceText = secret.ServiceSummary,
            IsRotation = secret.IsRotation
        };

    public static string StatusTone(KeyStatus status) => status switch
    {
        KeyStatus.Active => "green",
        KeyStatus.Expired => "red",
        KeyStatus.Revoked => "red",
        KeyStatus.UnknownOutcome => "amber",
        _ => "gray"
    };

    public static string ServiceText(string name, ServiceEnvironment environment) => $"{name} ({environment.GetDisplayName()})";

    public static string PermissionsText(KeyControllerContract? contract) =>
        contract?.Supports(KeyControllerCapability.Permissions) == true ? "Understøttet" : PermissionsNotSupported;

    /// <summary>Versionen, som formularerne sender med (servicens UpdatedAt i ticks). Se KeyManager.</summary>
    public static long Version(RemoteKeyDto key) => key.RemoteUpdatedAt.AsUtc().Ticks;

    private static string ExpiryText(DateTime? expiresAt, DisplayTimeZone timeZone) =>
        timeZone.ValidThrough(expiresAt) is { } date ? date.ToString(DisplayTimeZone.DateFormat, CultureInfo.InvariantCulture) : "Intet udløb";

    private static string? ExpiryTone(DateTime? expiresAt, DateTime now) => expiresAt is not { } value
        ? null
        : value.AsUtc() <= now ? "red"
        : value.AsUtc() <= now.AddDays(ExpiresSoonDays) ? "amber"
        : null;

    private static string MinDate(DisplayTimeZone timeZone, DateTime now) =>
        timeZone.Today(now).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static OptionViewModel Option(string value, string text, bool selected) => new() { Value = value, Text = text, Selected = selected };
}
