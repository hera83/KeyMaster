using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Audit;
using keymaster.Repositories.Services.Dtos;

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
        this ServiceSearchResultDto result, SearchServicesDto search, ServiceFilterOptionsDto options, bool canManage) => new()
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
            HasMcp = x.HasMcp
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

    public static DetailsServicesViewModel ToDetailsServicesViewModel(this ServiceDto dto, bool canManage) => new()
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
            Interface(dto, ServiceEndpointKind.KeyController, "key", "Nøgleadministration. Forbindelsen testes, når Master Key bruges første gang."),
            Interface(dto, ServiceEndpointKind.Rest, "server", "Health-endpointet, som overvågningen kalder."),
            Interface(dto, ServiceEndpointKind.Mcp, "code", "MCP-serveren. Valgfri og deler nøgleadministrationen med REST.")
        ],
        Keys = dto.ToServiceKeyViewModels(),
        CanManage = canManage,
        IsArchived = dto.Status == ServiceStatus.Archived,
        CanPause = dto.Status == ServiceStatus.Active,
        CanResume = dto.Status == ServiceStatus.Paused && dto.ActivatedAt is not null,
        HasMonitorKey = dto.CredentialFor(ServiceCredentialPurpose.Monitor) is not null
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

    public static MonitorKeyServicesViewModel ToMonitorKeyServicesViewModel(this ServiceDto dto)
    {
        var credential = dto.CredentialFor(ServiceCredentialPurpose.Monitor);
        return new MonitorKeyServicesViewModel
        {
            Header = dto.ToServiceHeaderViewModel(),
            HasMonitorKey = credential is not null,
            RotatedAt = credential?.RotatedAt ?? credential?.CreatedAt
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
    public static string Summary(ServiceDto dto) => $"{dto.Name} ({dto.Environment.GetDisplayName()})";

    public static string StatusTone(ServiceStatus status) => status switch
    {
        ServiceStatus.Active => "green",
        ServiceStatus.Draft => "blue",
        ServiceStatus.Paused => "amber",
        _ => "gray"
    };

    private static ServiceInterfaceViewModel Interface(ServiceDto dto, ServiceEndpointKind kind, string icon, string help)
    {
        var url = dto.UrlFor(kind);
        return new ServiceInterfaceViewModel
        {
            Name = kind.GetDisplayName(),
            Icon = icon,
            Url = url,
            StatusText = url is null ? "Ikke konfigureret" : "Ukendt",
            StatusTone = "gray",
            Help = url is null ? "Grænsefladen er ikke sat op for servicen." : help
        };
    }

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
