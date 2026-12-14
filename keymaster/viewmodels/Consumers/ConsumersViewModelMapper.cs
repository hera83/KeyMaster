using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Audit;
using keymaster.Infrastructure.Time;
using keymaster.Managers.Keys.Dtos;
using keymaster.Repositories.Consumers.Dtos;
using keymaster.ViewModels.ApiKeys;

namespace keymaster.ViewModels.Consumers;

public static class ConsumersViewModelMapper
{
    public static IndexConsumersViewModel ToIndexConsumersViewModel(this List<ConsumerListItemDto> items, bool canManage) => new()
    {
        Items = [.. items.Select(x => new ConsumerListItemViewModel
        {
            Id = x.Id,
            Name = x.Name,
            TypeText = x.Type.GetDisplayName(),
            OwnerName = x.OwnerName,
            PrimaryEmail = x.PrimaryEmail,
            ServiceCount = x.ServiceCount,
            KeyCount = x.KeyCount
        })],
        CanManage = canManage
    };

    public static DetailsConsumersViewModel ToDetailsConsumersViewModel(
        this ConsumerDto dto, KeyListDto keys, bool canManage, DisplayTimeZone timeZone, DateTime now) => new()
    {
        Id = dto.Id,
        Name = dto.Name,
        TypeText = dto.Type.GetDisplayName(),
        OwnerName = dto.OwnerName,
        PrimaryEmail = dto.PrimaryEmail,
        SecondaryEmail = dto.SecondaryEmail,
        Purpose = dto.Purpose,
        Notes = dto.Notes,
        CreatedAt = dto.CreatedAt,
        Keys = [.. keys.Keys.Items.Select(x => x.ToApiKeyListItemViewModel(timeZone, now))],
        TotalKeyCount = keys.Keys.TotalCount,
        CanManage = canManage
    };

    public static EditConsumersViewModel ToEditConsumersViewModel(this ConsumerDto dto) => new()
    {
        Id = dto.Id,
        Name = dto.Name,
        Type = dto.Type,
        OwnerName = dto.OwnerName,
        PrimaryEmail = dto.PrimaryEmail,
        SecondaryEmail = dto.SecondaryEmail,
        Purpose = dto.Purpose,
        Notes = dto.Notes
    };

    public static SaveConsumerDto ToSaveConsumerDto(this ConsumerFormViewModel model) => new()
    {
        Name = model.Name.Trim(),
        Type = model.Type ?? ConsumerType.Application,
        OwnerName = Clean(model.OwnerName),
        PrimaryEmail = Clean(model.PrimaryEmail),
        SecondaryEmail = Clean(model.SecondaryEmail),
        Purpose = Clean(model.Purpose),
        Notes = Clean(model.Notes)
    };

    public static AuditRecord ToCreatedAuditRecord(this ConsumerDto dto) => Record(dto, AuditActions.ConsumerCreated, AuditChanges.Values(
        ("Navn", dto.Name),
        ("Type", dto.Type.GetDisplayName()),
        ("Ansvarlig", dto.OwnerName),
        ("E-mail", dto.PrimaryEmail)));

    public static AuditRecord ToUpdatedAuditRecord(this ConsumerDto before, ConsumerDto after) => Record(after, AuditActions.ConsumerUpdated,
        AuditChanges.Describe(
            ("Navn", before.Name, after.Name),
            ("Type", before.Type.GetDisplayName(), after.Type.GetDisplayName()),
            ("Ansvarlig", before.OwnerName, after.OwnerName),
            ("E-mail", before.PrimaryEmail, after.PrimaryEmail),
            ("Sekundær e-mail", before.SecondaryEmail, after.SecondaryEmail),
            ("Formål", before.Purpose, after.Purpose),
            ("Noter", before.Notes, after.Notes)) ?? "Ingen ændringer");

    public static AuditRecord ToDeletedAuditRecord(this ConsumerDto dto, AuditResult result, string? changes = null) =>
        Record(dto, AuditActions.ConsumerDeleted, changes ?? "Nøglerne er bevaret uden forbruger.", result);

    private static AuditRecord Record(ConsumerDto dto, string action, string changes, AuditResult result = AuditResult.Success) => new()
    {
        Action = action,
        Result = result,
        TargetType = AuditTargets.Consumer,
        TargetId = dto.Id.ToString(),
        TargetName = dto.Name,
        Changes = changes
    };

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
