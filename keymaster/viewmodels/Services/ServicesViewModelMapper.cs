using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Audit;
using keymaster.Managers.Incidents.Dtos;
using keymaster.Managers.Keys.Dtos;
using keymaster.Managers.KeySync.Dtos;
using keymaster.Managers.Monitoring.Dtos;
using keymaster.Repositories.Services.Dtos;
using keymaster.Repositories.SyncRuns.Dtos;
using keymaster.Services.KeyController;
using keymaster.ViewModels.Monitoring;
using keymaster.ViewModels.Shared;

namespace keymaster.ViewModels.Services;

public static class ServicesViewModelMapper
{
    public static SearchServicesDto ToSearchServicesDto(
        string? text, ServiceEnvironment? environment, string? group, ServiceStatus? status, string? owner,
        int page, int pageSize, ServiceAccessDto access) => new()
    {
        Text = string.IsNullOrWhiteSpace(text) ? null : text.Trim(),
        Environment = environment,
        Group = string.IsNullOrWhiteSpace(group) ? null : group.Trim(),
        Status = status,
        Owner = string.IsNullOrWhiteSpace(owner) ? null : owner.Trim(),
        Page = page,
        PageSize = pageSize,
        Access = access
    };

    public static IndexServicesViewModel ToIndexServicesViewModel(
        this ServiceSearchResultDto result, SearchServicesDto search, ServiceFilterOptionsDto options, bool canManage,
        IReadOnlyDictionary<Guid, InterfaceStatusDto> statuses) => new()
    {
        Q = search.Text,
        Environment = search.Environment,
        Group = search.Group,
        Status = search.Status,
        Owner = search.Owner,
        EnvironmentOptions = [.. Enum.GetValues<ServiceEnvironment>().Select(x => Option(x.ToString(), x.GetDisplayName(), x == search.Environment))],
        StatusOptions = [.. Enum.GetValues<ServiceStatus>().Select(x => Option(x.ToString(), x.GetDisplayName(), x == search.Status))],
        GroupOptions = [.. options.Groups.Select(x => Option(x, x, string.Equals(x, search.Group, StringComparison.OrdinalIgnoreCase)))],
        OwnerOptions = [.. options.Owners.Select(x => Option(x, x, x == search.Owner))],
        Items = [.. result.Items.Select(x => new ServiceListItemViewModel
        {
            Id = x.Id,
            Name = x.Name,
            Description = x.Description,
            EnvironmentText = x.Environment.GetDisplayName(),
            Group = x.Group,
            OwnerName = x.OwnerName,
            Status = x.Status,
            StatusText = x.Status.GetDisplayName(),
            StatusTone = StatusTone(x.Status),
            KeyControllerUrl = x.KeyControllerUrl,
            HasRest = x.HasRest,
            HasMcp = x.HasMcp,
            KeyControllerStatus = Monitored(statuses, x.Id, s => s.KeyController),
            RestStatus = Monitored(statuses, x.Id, s => s.Rest),
            McpStatus = Monitored(statuses, x.Id, s => s.Mcp)
        })],
        Page = result.Page,
        PageSize = result.PageSize,
        TotalCount = result.TotalCount,
        CanManage = canManage,
        HasAnyAccess = search.Access.AllServices || search.Access.Environments.Count > 0 || search.Access.ServiceIds.Count > 0
    };

    public static ServiceHeaderViewModel ToServiceHeaderViewModel(this ServiceDto dto) => new()
    {
        Id = dto.Id,
        Name = dto.Name,
        Description = dto.Description,
        EnvironmentText = dto.Environment.GetDisplayName(),
        Status = dto.Status,
        StatusText = dto.Status.GetDisplayName(),
        StatusTone = StatusTone(dto.Status),
        StatusDescription = dto.Status.GetDisplayDescription()
    };

    public static HistoryServicesViewModel ToHistoryServicesViewModel(this ServiceDto dto, List<ServiceHistoryEntryDto> entries, bool canOpenAudit) => new()
    {
        Header = dto.ToServiceHeaderViewModel(),
        CanOpenAudit = canOpenAudit,
        Entries = [.. entries.Select(x => new ServiceHistoryItemViewModel
        {
            At = x.At.AsUtc(),
            KindText = x.Kind.GetDisplayName(),
            Tone = x.Failed ? "red" : x.Kind == ServiceHistoryEntryKind.Incident ? "green" : "gray",
            Title = x.Title,
            Detail = x.Detail,
            Actor = x.Actor,
            IncidentId = x.IncidentId,
            AuditEntryId = x.AuditEntryId
        })]
    };

    public static DetailsServicesViewModel ToDetailsServicesViewModel(
        this ServiceDto dto, bool canManage, InterfaceStatusDto? statuses, MonitorKeyDto? monitorKey, string? returnUrl) => new()
    {
        Header = dto.ToServiceHeaderViewModel(),
        Group = dto.Group,
        OwnerName = dto.OwnerName,
        OwnerEmail = dto.OwnerEmail,
        Version = dto.Version,
        ProjectTypeText = dto.ProjectType.GetDisplayName(),
        BaseUrl = dto.BaseUrl,
        OpenApiUrl = dto.OpenApiUrl,
        CreatedAt = dto.CreatedAt,
        UpdatedAt = dto.UpdatedAt,
        ActivatedAt = dto.ActivatedAt,
        ArchivedAt = dto.ArchivedAt,
        ArchivedReason = dto.ArchivedReason,
        Interfaces =
        [
            WithSync(Interface(dto, ServiceEndpointKind.KeyController, "key", "Nøgleadministration med Master Key. Test og synkronisering står på fanen KeyController.", statuses?.KeyController), dto),
            Interface(dto, ServiceEndpointKind.Rest, "server", "Health-endpointet, som overvågningen kalder. Detaljer på fanen REST API.", statuses?.Rest),
            Interface(dto, ServiceEndpointKind.Mcp, "code", "MCP-serveren. Valgfri og deler nøgleadministrationen med REST.", statuses?.Mcp)
        ],
        Keys = dto.ToServiceKeyViewModels(),
        CanManage = canManage,
        IsArchived = dto.Status == ServiceStatus.Archived,
        CanPause = dto.Status == ServiceStatus.Active,
        CanResume = dto.Status == ServiceStatus.Paused && dto.ActivatedAt is not null,
        HasMonitorKey = dto.CredentialFor(ServiceCredentialPurpose.Monitor) is not null,
        MonitorKey = dto.ToMonitorKeyActionViewModel(monitorKey, canManage, returnUrl, showManualLink: true)
    };

    public static List<ServiceKeyViewModel> ToServiceKeyViewModels(this ServiceDto dto) =>
        [.. Enum.GetValues<ServiceCredentialPurpose>().Select(purpose =>
        {
            var credential = dto.CredentialFor(purpose);
            return new ServiceKeyViewModel
            {
                Name = purpose.GetDisplayName(),
                Description = purpose.GetDisplayDescription(),
                IsSet = credential is not null,
                SetAt = credential?.CreatedAt,
                RotatedAt = credential?.RotatedAt,
                LastValidatedAt = credential?.LastValidatedAt
            };
        })];

    public static EditServicesViewModel ToEditServicesViewModel(this ServiceDto dto) => new()
    {
        Id = dto.Id,
        ConcurrencyStamp = dto.ConcurrencyStamp,
        Name = dto.Name,
        Environment = dto.Environment,
        Description = dto.Description,
        Group = dto.Group,
        OwnerName = dto.OwnerName,
        OwnerEmail = dto.OwnerEmail,
        Version = dto.Version,
        ProjectType = dto.ProjectType,
        BaseUrl = dto.BaseUrl,
        KeyControllerUrl = dto.UrlFor(ServiceEndpointKind.KeyController) ?? string.Empty,
        RestUrl = dto.UrlFor(ServiceEndpointKind.Rest),
        McpUrl = dto.UrlFor(ServiceEndpointKind.Mcp),
        OpenApiUrl = dto.OpenApiUrl
    };

    public static MasterKeyServicesViewModel ToMasterKeyServicesViewModel(this ServiceDto dto)
    {
        var credential = dto.CredentialFor(ServiceCredentialPurpose.Master);
        return new MasterKeyServicesViewModel
        {
            Header = dto.ToServiceHeaderViewModel(),
            RotatedAt = credential?.RotatedAt ?? credential?.CreatedAt,
            LastValidatedAt = credential?.LastValidatedAt
        };
    }

    public static MonitorKeyServicesViewModel ToMonitorKeyServicesViewModel(this ServiceDto dto, MonitorKeyDto? monitorKey, string? returnUrl)
    {
        var credential = dto.CredentialFor(ServiceCredentialPurpose.Monitor);
        return new MonitorKeyServicesViewModel
        {
            Header = dto.ToServiceHeaderViewModel(),
            HasMonitorKey = credential is not null,
            RotatedAt = credential?.RotatedAt ?? credential?.CreatedAt,
            MonitorKeyAction = dto.ToMonitorKeyActionViewModel(monitorKey, true, returnUrl, "btn primary")
        };
    }

    public static ArchiveServicesViewModel ToArchiveServicesViewModel(this ServiceDto dto, string? reason = null) => new()
    {
        Header = dto.ToServiceHeaderViewModel(),
        Keys = dto.ToServiceKeyViewModels(),
        Reason = reason ?? string.Empty
    };

    /// <summary>Feltværdierne til repositoriet. Kaldes kun med en gyldig model (Environment og ProjectType er sat).</summary>
    public static SaveServiceDto ToSaveServiceDto(this ServiceFormViewModel model) => new()
    {
        Name = model.Name.Trim(),
        Environment = model.Environment!.Value,
        Description = model.Description,
        Group = model.Group,
        OwnerName = model.OwnerName,
        OwnerEmail = model.OwnerEmail,
        Version = model.Version,
        ProjectType = model.ProjectType!.Value,
        BaseUrl = model.BaseUrl,
        KeyControllerUrl = model.KeyControllerUrl.Trim(),
        RestUrl = model.RestUrl,
        McpUrl = model.McpUrl,
        OpenApiUrl = model.OpenApiUrl
    };

    /// <summary>Udfylder URL'erne ud fra projekttype og base-URL. False, hvis typen er Andet eller base-URL'en mangler.</summary>
    public static bool FillUrls(this ServiceFormViewModel model)
    {
        if (model.ProjectType is not { } projectType || ServiceUrlTemplates.Derive(projectType, model.BaseUrl) is not { } urls)
        {
            return false;
        }

        model.KeyControllerUrl = urls.KeyController ?? string.Empty;
        model.RestUrl = urls.Rest;
        model.McpUrl = urls.Mcp;
        model.OpenApiUrl = urls.OpenApi;
        return true;
    }

    public static AuditRecord ToRegisteredAuditRecord(this ServiceDto dto) => Record(dto, AuditActions.ServiceRegistered,
        changes: AuditChanges.Values(
            ("Navn", dto.Name),
            ("Miljø", dto.Environment.GetDisplayName()),
            ("Projekttype", dto.ProjectType.GetDisplayName()),
            ("Gruppe", dto.Group),
            ("Ansvarlig", dto.OwnerName),
            ("Ansvarligs e-mail", dto.OwnerEmail),
            ("Version", dto.Version),
            ("Base-URL", dto.BaseUrl),
            ("KeyController-URL", dto.UrlFor(ServiceEndpointKind.KeyController)),
            ("REST-URL", dto.UrlFor(ServiceEndpointKind.Rest)),
            ("MCP-URL", dto.UrlFor(ServiceEndpointKind.Mcp)),
            ("OpenAPI-dokument", dto.OpenApiUrl),
            ("Overvågningsnøgle", AuditChanges.YesNo(dto.CredentialFor(ServiceCredentialPurpose.Monitor) is not null))));

    public static AuditRecord ToUpdatedAuditRecord(this ServiceDto before, ServiceDto after) => Record(after, AuditActions.ServiceUpdated,
        changes: AuditChanges.Describe(
            ("Navn", before.Name, after.Name),
            ("Miljø", before.Environment.GetDisplayName(), after.Environment.GetDisplayName()),
            ("Beskrivelse", before.Description, after.Description),
            ("Projekttype", before.ProjectType.GetDisplayName(), after.ProjectType.GetDisplayName()),
            ("Gruppe", before.Group, after.Group),
            ("Ansvarlig", before.OwnerName, after.OwnerName),
            ("Ansvarligs e-mail", before.OwnerEmail, after.OwnerEmail),
            ("Version", before.Version, after.Version),
            ("Base-URL", before.BaseUrl, after.BaseUrl),
            ("KeyController-URL", before.UrlFor(ServiceEndpointKind.KeyController), after.UrlFor(ServiceEndpointKind.KeyController)),
            ("REST-URL", before.UrlFor(ServiceEndpointKind.Rest), after.UrlFor(ServiceEndpointKind.Rest)),
            ("MCP-URL", before.UrlFor(ServiceEndpointKind.Mcp), after.UrlFor(ServiceEndpointKind.Mcp)),
            ("OpenAPI-dokument", before.OpenApiUrl, after.OpenApiUrl)));

    public static AuditRecord ToArchivedAuditRecord(this ServiceDto dto, string reason) =>
        Record(dto, AuditActions.ServiceArchived, reason: reason);

    public static AuditRecord ToStatusAuditRecord(this ServiceDto before, ServiceDto after, string action) =>
        Record(after, action, changes: AuditChanges.Describe(("Status", before.Status.GetDisplayName(), after.Status.GetDisplayName())));

    public static AuditRecord ToMasterKeyReplacedAuditRecord(this ServiceDto dto) =>
        Record(dto, AuditActions.ServiceMasterKeyReplaced, changes: "Master Key: ny værdi gemt i secret store");

    public static AuditRecord ToMonitorKeyChangedAuditRecord(this ServiceDto dto, string change) =>
        Record(dto, AuditActions.ServiceMonitorKeyChanged, changes: $"Overvågningsnøgle: {change}");

    /// <summary>Kort beskrivelse til beskeder og revisionsloggen, fx "Address Service (Produktion)".</summary>
    public static MailRulesServicesViewModel ToMailRulesServicesViewModel(this ServiceDto dto, NotificationRuleFormViewModel form) => new()
    {
        Header = dto.ToServiceHeaderViewModel(),
        Form = form,
        IsArchived = dto.Status == ServiceStatus.Archived
    };

    public static string Summary(ServiceDto dto) => $"{dto.Name} ({dto.Environment.GetDisplayName()})";

    public static string StatusTone(ServiceStatus status) => status switch
    {
        ServiceStatus.Active => "green",
        ServiceStatus.Draft => "blue",
        ServiceStatus.Paused => "amber",
        _ => "gray"
    };

    private static ServiceInterfaceViewModel Interface(
        ServiceDto dto, ServiceEndpointKind kind, string icon, string help, MonitorEvaluation? monitored)
    {
        var url = dto.UrlFor(kind);
        var status = (monitored ?? new MonitorEvaluation(
            url is null ? MonitorStatus.NotConfigured : MonitorStatus.Unknown, MonitorReason.None, string.Empty)).ToStatusViewModel();
        return new ServiceInterfaceViewModel
        {
            Name = kind.GetDisplayName(),
            Icon = icon,
            Url = url,
            StatusText = status.Text,
            StatusTone = status.Tone,
            StatusIcon = status.Icon,
            StatusDescription = status.Description,
            StatusMessage = string.IsNullOrWhiteSpace(status.Message) ? null : status.Message,
            Help = url is null ? "Grænsefladen er ikke sat op for servicen." : help
        };
    }

    /// <summary>KeyController-kortet viser også synkroniseringen, fordi overvågningen kun siger, om KeyController svarer.</summary>
    private static ServiceInterfaceViewModel WithSync(ServiceInterfaceViewModel item, ServiceDto dto)
    {
        if (item.Url is not null)
        {
            (item.SyncText, item.SyncTone, item.SyncDescription) = KeyControllerStatus(dto);
        }

        return item;
    }

    /// <summary>Overvågningens status for én grænseflade på servicelisten. Uden status (fx en ny service) vises Ukendt.</summary>
    private static MonitorStatusViewModel Monitored(
        IReadOnlyDictionary<Guid, InterfaceStatusDto> statuses, Guid serviceId, Func<InterfaceStatusDto, MonitorEvaluation> select) =>
        (statuses.TryGetValue(serviceId, out var status)
            ? select(status)
            : new MonitorEvaluation(MonitorStatus.Unknown, MonitorReason.None, string.Empty)).ToStatusViewModel();

    /// <summary>KeyControllerens status ud fra seneste test og synkronisering.</summary>
    public static (string Text, string Tone, string Description) KeyControllerStatus(ServiceDto dto)
    {
        var test = dto.KeyControllerTest;
        var testFailed = test is not null && test.Outcome != nameof(KeyControllerOutcome.Success);
        if (testFailed && (dto.KeysSyncedAt is null || test!.TestedAt >= dto.KeysSyncedAt))
        {
            return ("Fejl", "red", "Seneste test af Master Key fejlede. Se resultatet nedenfor.");
        }
        if (dto.KeysStale)
        {
            return ("Forældet", "amber", "Seneste synkronisering fejlede. Kopien af nøglerne er bevaret, men kan være forældet.");
        }
        if (dto.KeysSyncedAt is not null)
        {
            return ("Synkroniseret", "green", "Master Key virker, og nøglerne er synkroniseret.");
        }
        if (test is not null)
        {
            return ("Master Key godkendt", "green", "Master Key er godkendt. Nøglerne synkroniseres, når servicen er aktiv.");
        }

        return ("Ikke testet", "gray", "Master Key er ikke testet mod KeyController endnu.");
    }

    public static KeyControllerServicesViewModel ToKeyControllerServicesViewModel(
        this ServiceDto dto, KeyControllerOverviewDto overview, bool isAdministrator, bool canManageKeys, TimeSpan syncInterval)
    {
        var contract = KeyControllerContract.Find(dto.ContractVersion);
        var master = dto.CredentialFor(ServiceCredentialPurpose.Master);
        var masterChangedAt = master?.RotatedAt ?? master?.CreatedAt;
        var (statusText, statusTone, statusDescription) = KeyControllerStatus(dto);
        var archived = dto.Status == ServiceStatus.Archived;

        return new KeyControllerServicesViewModel
        {
            Header = dto.ToServiceHeaderViewModel(),
            Url = dto.UrlFor(ServiceEndpointKind.KeyController),
            ContractText = contract?.DisplayName ?? $"Ukendt ({dto.ContractVersion})",
            Capabilities = [.. Enum.GetValues<KeyControllerCapability>().Select(x => new CapabilityViewModel
            {
                Name = x.GetDisplayName(),
                Supported = contract?.Supports(x) == true
            })],
            StatusText = statusText,
            StatusTone = statusTone,
            StatusDescription = statusDescription,
            MasterKeyChangedAt = masterChangedAt,
            MasterKeyValidatedAt = master?.LastValidatedAt,
            Test = dto.KeyControllerTest is { } test ? ToConnectionTestViewModel(test, contract) : null,
            TestIsOutdated = dto.KeyControllerTest is { } last && master?.RotatedAt > last.TestedAt,
            KeysSyncedAt = dto.KeysSyncedAt,
            KeysSyncAttemptedAt = dto.KeysSyncAttemptedAt,
            IsStale = dto.KeysStale,
            KeyCount = overview.Keys.Present,
            ActiveKeyCount = overview.Keys.Active,
            RemovedKeyCount = overview.Keys.Removed,
            IntervalText = IntervalText(syncInterval),
            RecentRuns = [.. overview.RecentRuns.Select(ToSyncRunViewModel)],
            CanTest = isAdministrator && !archived,
            CanSync = canManageKeys && dto.Status == ServiceStatus.Active,
            SyncUnavailableReason = !canManageKeys || dto.Status == ServiceStatus.Active ? null : dto.Status switch
            {
                ServiceStatus.Draft => "Servicen er en kladde. Den synkroniseres, når Master Key er testet.",
                ServiceStatus.Paused => "Servicen er pauset og synkroniseres ikke.",
                _ => "Servicen er arkiveret og synkroniseres ikke."
            },
            CanChangeMasterKey = isAdministrator && !archived
        };
    }

    private static ConnectionTestViewModel ToConnectionTestViewModel(KeyControllerTestDto test, KeyControllerContract? contract)
    {
        var outcome = Enum.TryParse<KeyControllerOutcome>(test.Outcome, out var parsed) ? parsed : (KeyControllerOutcome?)null;
        var reached = test.StatusCode is not null;
        var accepted = outcome is KeyControllerOutcome.Success || (outcome is KeyControllerOutcome.InvalidResponse && test.StatusCode is >= 200 and < 300);

        ConnectionCheckViewModel connection = reached
            ? new() { Name = "KeyController-forbindelse", ResultText = "OK", Tone = "green", Detail = $"Svarede {test.StatusCode} på {test.DurationMs} ms." }
            : new()
            {
                Name = "KeyController-forbindelse",
                ResultText = outcome == KeyControllerOutcome.Blocked ? "Blokeret" : "Fejl",
                Tone = "red",
                Detail = outcome?.GetDisplayName()
            };

        ConnectionCheckViewModel masterKey = new() { Name = "Master Key" };
        (masterKey.ResultText, masterKey.Tone, masterKey.Detail) = outcome switch
        {
            _ when accepted => ("Accepteret", "green", "KeyController godkendte nøglen."),
            KeyControllerOutcome.Unauthorized => ("Afvist", "red", "KeyController svarede 401."),
            KeyControllerOutcome.Forbidden => ("Ingen adgang", "red", "KeyController svarede 403."),
            _ when reached => ("Ukendt", "amber", outcome?.GetDisplayName()),
            _ => ("Ikke testet", "gray", "Servicen kunne ikke nås.")
        };

        ConnectionCheckViewModel keyList = new() { Name = "Nøgleliste" };
        (keyList.ResultText, keyList.Tone, keyList.Detail) = outcome switch
        {
            KeyControllerOutcome.Success => ($"{test.KeyCount} nøgler læst", "green", "Hele listen blev læst (GetAll)."),
            KeyControllerOutcome.InvalidResponse => ("Ugyldigt svar", "red", "Listen kunne ikke læses helt."),
            _ => ("Ikke læst", "gray", null)
        };

        var permissionsSupported = contract?.Supports(KeyControllerCapability.Permissions) == true;
        ConnectionCheckViewModel permissions = new()
        {
            Name = "Rettigheder",
            ResultText = permissionsSupported ? "Understøttet" : "Ikke understøttet",
            Tone = "gray",
            Detail = permissionsSupported ? null : $"{contract?.DisplayName ?? "Kontrakten"} har ingen rettigheder pr. nøgle. Master Key kan alt."
        };

        return new ConnectionTestViewModel
        {
            TestedAt = test.TestedAt,
            OutcomeText = outcome?.GetDisplayName() ?? test.Outcome,
            OutcomeTone = outcome switch
            {
                KeyControllerOutcome.Success => "green",
                KeyControllerOutcome.UnknownOutcome => "amber",
                _ => "red"
            },
            Message = test.Message,
            DurationMs = test.DurationMs,
            Checks = [connection, masterKey, keyList, permissions]
        };
    }

    private static SyncRunViewModel ToSyncRunViewModel(SyncRunDto run)
    {
        var outcome = Enum.TryParse<KeyControllerOutcome>(run.ErrorCode, out var parsed) ? parsed.GetDisplayName() : run.ErrorCode;
        return new SyncRunViewModel
        {
            StartedAt = run.StartedAt,
            TriggerText = run.Trigger.GetDisplayName(),
            OutcomeText = run.Outcome.GetDisplayName(),
            OutcomeTone = run.Outcome switch
            {
                SyncRunOutcome.Succeeded => "green",
                SyncRunOutcome.Failed => "red",
                _ => "blue"
            },
            ResultText = run.Outcome == SyncRunOutcome.Succeeded
                ? $"{run.KeyCount} nøgler · {run.AddedCount} nye · {run.UpdatedCount} ændrede · {run.RemovedCount} fjernede"
                : null,
            ErrorText = run.Outcome == SyncRunOutcome.Failed ? $"{outcome}: {run.ErrorMessage}" : null,
            DurationMs = run.DurationMs,
            CorrelationId = run.CorrelationId
        };
    }

    /// <summary>Intervallet med ord, fx "hver time", "hver 2. time" eller "hvert 15. minut".</summary>
    public static string IntervalText(TimeSpan interval) => interval.TotalSeconds switch
    {
        3600 => "hver time",
        var s when s % 3600 == 0 => $"hver {s / 3600:0}. time",
        60 => "hvert minut",
        var s when s % 60 == 0 => $"hvert {s / 60:0}. minut",
        var s => $"hvert {s:0}. sekund"
    };

    public static string KeySyncText(KeySyncResultDto result) =>
        $"{result.KeyCount} nøgler ({result.Added} nye, {result.Updated} ændrede, {result.Removed} fjernede)." +
        (result.Reconciled > 0 ? $" {result.Reconciled} ventende handlinger er afstemt." : string.Empty);

    private static AuditRecord Record(ServiceDto dto, string action, string? changes = null, string? reason = null) => new()
    {
        Action = action,
        TargetType = AuditTargets.Service,
        TargetId = dto.Id.ToString(),
        TargetName = Summary(dto),
        ServiceId = dto.Id,
        ServiceName = dto.Name,
        Environment = dto.Environment.GetDisplayName(),
        Changes = changes,
        Reason = reason
    };

    private static FilterOptionViewModel Option(string value, string text, bool selected) => new() { Value = value, Text = text, Selected = selected };
}
