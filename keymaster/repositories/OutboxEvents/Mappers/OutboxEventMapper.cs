using keymaster.Data.Configurations;
using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Repositories.OutboxEvents.Dtos;

namespace keymaster.Repositories.OutboxEvents.Mappers;

public static class OutboxEventMapper
{
    public static OutboxEvent ToEntity(this CreateOutboxEventDto dto) => new()
    {
        Type = dto.Type,
        ServiceId = dto.ServiceId,
        RelatedId = dto.RelatedId,
        DedupKey = dto.DedupKey,
        OccurredAt = dto.OccurredAt,
        Payload = SecretRedactor.Redact(dto.Payload).Truncate(OutboxEventConfiguration.PayloadLength)!
    };
}
