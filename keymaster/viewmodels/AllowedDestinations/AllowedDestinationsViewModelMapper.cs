using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Audit;
using keymaster.Infrastructure.Outbound;
using keymaster.Repositories.AllowedDestinations.Dtos;

namespace keymaster.ViewModels.AllowedDestinations;

public static class AllowedDestinationsViewModelMapper
{
    public static IndexAllowedDestinationsViewModel ToIndexAllowedDestinationsViewModel(
        this List<AllowedDestinationDto> destinations, bool requireAllowlistForPublicAddresses) => new()
    {
        RequireAllowlistForPublicAddresses = requireAllowlistForPublicAddresses,
        Items = destinations.Select(x => new AllowedDestinationListItemViewModel
        {
            Id = x.Id,
            Host = x.Host,
            KindText = KindText(x.Host),
            PortText = PortText(x.Port),
            PurposeText = PurposeText(x.Purpose),
            AllowHttp = x.AllowHttp,
            Description = x.Description,
            UpdatedAt = x.UpdatedAt,
            Summary = Summary(x)
        }).ToList()
    };

    public static EditAllowedDestinationsViewModel ToEditAllowedDestinationsViewModel(this AllowedDestinationDto dto) => new()
    {
        Id = dto.Id,
        Host = dto.Host,
        Port = dto.Port,
        Purpose = dto.Purpose,
        AllowHttp = dto.AllowHttp,
        Description = dto.Description
    };

    /// <summary>Host normaliseres med DestinationPattern (små bogstaver, punycode, net-adressen i et CIDR). Kaldes kun med en gyldig model.</summary>
    public static SaveAllowedDestinationDto ToSaveAllowedDestinationDto(this AllowedDestinationFormViewModel model)
    {
        if (!DestinationPattern.TryParse(model.Host, out var pattern, out var error))
        {
            throw new InvalidOperationException(error);
        }

        return new SaveAllowedDestinationDto
        {
            Host = pattern!.Value,
            Port = model.Port,
            Purpose = model.Purpose,
            AllowHttp = model.AllowHttp,
            Description = model.Description
        };
    }

    public static TestAllowedDestinationsViewModel ToTestAllowedDestinationsViewModel(this TestAllowedDestinationsViewModel model, OutboundProbeResult result) => new()
    {
        Url = model.Url,
        Purpose = model.Purpose,
        Result = result
    };

    public static AuditRecord ToCreatedAuditRecord(this AllowedDestinationDto dto) => new()
    {
        Action = AuditActions.DestinationCreated,
        TargetType = AuditTargets.AllowedDestination,
        TargetId = dto.Id.ToString(),
        TargetName = Summary(dto),
        Changes = AuditChanges.Values(
            ("Vært", dto.Host),
            ("Port", PortText(dto.Port)),
            ("Formål", PurposeText(dto.Purpose)),
            ("Tillad http", AuditChanges.YesNo(dto.AllowHttp)),
            ("Beskrivelse", dto.Description))
    };

    public static AuditRecord ToUpdatedAuditRecord(this AllowedDestinationDto before, AllowedDestinationDto after) => new()
    {
        Action = AuditActions.DestinationUpdated,
        TargetType = AuditTargets.AllowedDestination,
        TargetId = after.Id.ToString(),
        TargetName = Summary(after),
        Changes = AuditChanges.Describe(
            ("Vært", before.Host, after.Host),
            ("Port", PortText(before.Port), PortText(after.Port)),
            ("Formål", PurposeText(before.Purpose), PurposeText(after.Purpose)),
            ("Tillad http", AuditChanges.YesNo(before.AllowHttp), AuditChanges.YesNo(after.AllowHttp)),
            ("Beskrivelse", before.Description, after.Description))
    };

    public static AuditRecord ToDeletedAuditRecord(this AllowedDestinationDto dto, AuditResult result, string? reason) => new()
    {
        Action = AuditActions.DestinationDeleted,
        Result = result,
        TargetType = AuditTargets.AllowedDestination,
        TargetId = dto.Id.ToString(),
        TargetName = Summary(dto),
        Reason = reason
    };

    /// <summary>Kort beskrivelse til lister, beskeder og revisionsloggen, fx "192.168.1.0/24 · port 443 · Overvågning".</summary>
    public static string Summary(AllowedDestinationDto dto) =>
        $"{dto.Host} · {(dto.Port is null ? "alle porte" : $"port {dto.Port}")} · {PurposeText(dto.Purpose)}";

    private static string PortText(int? port) => port?.ToString() ?? "Alle";

    private static string PurposeText(OutboundPurpose? purpose) => purpose?.GetDisplayName() ?? "Alle formål";

    private static string KindText(string host) =>
        DestinationPattern.TryParse(host, out var pattern, out _)
            ? pattern!.Kind switch
            {
                DestinationPatternKind.Host => "Værtsnavn",
                DestinationPatternKind.Wildcard => "Alle underdomæner",
                DestinationPatternKind.Address => "IP-adresse",
                DestinationPatternKind.Network => "Net",
                _ => string.Empty
            }
            : "Ugyldig";
}
