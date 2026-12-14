using System.Linq.Expressions;
using keymaster.Data.Models;
using keymaster.Repositories.KeyMetadataEntries.Dtos;

namespace keymaster.Repositories.KeyMetadataEntries.Mappers;

public static class KeyMetadataEntryMapper
{
    public static readonly Expression<Func<KeyMetadataEntry, KeyMetadataEntryDto>> ToDtoExpression = x => new KeyMetadataEntryDto
    {
        Id = x.Id,
        ServiceId = x.ServiceId,
        RemoteKeyId = x.RemoteKeyId,
        ConsumerId = x.ConsumerId,
        ConsumerName = x.Consumer != null ? x.Consumer.Name : null,
        OwnerEmail = x.OwnerEmail,
        SecondaryEmail = x.SecondaryEmail,
        Notes = x.Notes,
        IsSystemKey = x.IsSystemKey,
        PendingOperation = x.PendingOperation,
        PendingName = x.PendingName,
        PendingSince = x.PendingSince,
        OutcomeNote = x.OutcomeNote,
        RevokedAt = x.RevokedAt,
        CreatedAt = x.CreatedAt,
        UpdatedAt = x.UpdatedAt
    };

    public static readonly Expression<Func<KeyMetadataEntry, PendingKeyCreateDto>> ToPendingCreateExpression = x => new PendingKeyCreateDto
    {
        Id = x.Id,
        ServiceId = x.ServiceId,
        ServiceName = x.Service!.Name,
        ServiceEnvironment = x.Service.Environment,
        Name = x.PendingName ?? string.Empty,
        PendingSince = x.PendingSince ?? x.CreatedAt,
        ConsumerName = x.Consumer != null ? x.Consumer.Name : null
    };

    public static void ApplyTo(this SaveKeyMetadataDto dto, KeyMetadataEntry entity)
    {
        entity.ConsumerId = dto.ConsumerId;
        entity.OwnerEmail = Clean(dto.OwnerEmail);
        entity.SecondaryEmail = Clean(dto.SecondaryEmail);
        entity.Notes = Clean(dto.Notes);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
