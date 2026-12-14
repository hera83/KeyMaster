using System.Linq.Expressions;
using keymaster.Data.Configurations;
using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Repositories.Incidents.Dtos;

namespace keymaster.Repositories.Incidents.Mappers;

public static class IncidentMapper
{
    public static readonly Expression<Func<Incident, IncidentDto>> ToDtoExpression = x => new IncidentDto
    {
        Id = x.Id,
        Number = x.Number,
        ServiceId = x.ServiceId,
        ServiceName = x.Service == null ? null : x.Service.Name,
        Environment = x.Service == null ? null : x.Service.Environment,
        EventType = x.EventType,
        Priority = x.Priority,
        Status = x.Status,
        Title = x.Title,
        Summary = x.Summary,
        DedupKey = x.DedupKey,
        SourceRef = x.SourceRef,
        OpenedAt = x.OpenedAt,
        LastChangedAt = x.LastChangedAt,
        AcknowledgedAt = x.AcknowledgedAt,
        AcknowledgedBy = x.AcknowledgedBy,
        ResolvedAt = x.ResolvedAt,
        InMaintenance = x.InMaintenance,
        NotifiedOpenedAt = x.NotifiedOpenedAt,
        EscalatedAt = x.EscalatedAt,
        NotifiedResolvedAt = x.NotifiedResolvedAt,
        Endpoints = x.Endpoints.OrderBy(e => e.Interface).Select(e => new IncidentEndpointDto
        {
            Interface = e.Interface,
            State = e.State,
            Status = e.Status,
            Reason = e.Reason,
            Message = e.Message,
            FirstFailedAt = e.FirstFailedAt,
            LastFailedAt = e.LastFailedAt,
            RecoveredAt = e.RecoveredAt
        }).ToList()
    };

    public static readonly Expression<Func<IncidentEvent, IncidentEventDto>> ToEventDtoExpression = x => new IncidentEventDto
    {
        Id = x.Id,
        At = x.At,
        Kind = x.Kind,
        Text = x.Text,
        Actor = x.Actor
    };

    public static readonly Expression<Func<OutboxEvent, OutboxEventDto>> ToOutboxDtoExpression = x => new OutboxEventDto
    {
        Id = x.Id,
        Type = x.Type,
        IncidentId = x.IncidentId,
        ServiceId = x.ServiceId,
        DedupKey = x.DedupKey,
        OccurredAt = x.OccurredAt,
        Payload = x.Payload,
        ProcessedAt = x.ProcessedAt,
        ProcessedNote = x.ProcessedNote
    };

    /// <summary>Outboxens nøgle: én pr. hændelse og type.</summary>
    public static string OutboxDedupKey(Guid incidentId, OutboxEventType type) => $"incident:{incidentId:N}:{type}";

    public static void ApplyTo(this SaveIncidentDto dto, Incident entity)
    {
        entity.ServiceId = dto.ServiceId;
        entity.EventType = dto.EventType;
        entity.Priority = dto.Priority;
        entity.Title = Truncate(SecretRedactor.Redact(dto.Title), IncidentConfiguration.TitleLength)!;
        entity.Summary = Truncate(SecretRedactor.Redact(dto.Summary), IncidentConfiguration.SummaryLength)!;
        entity.DedupKey = dto.DedupKey;
        entity.SourceRef = dto.SourceRef;
        entity.OpenedAt = dto.OpenedAt;
        entity.LastChangedAt = dto.LastChangedAt;
        entity.ResolvedAt = dto.ResolvedAt;
        entity.InMaintenance = dto.InMaintenance;
        entity.NotifiedOpenedAt = dto.NotifiedOpenedAt;
        entity.EscalatedAt = dto.EscalatedAt;
        entity.NotifiedResolvedAt = dto.NotifiedResolvedAt;
        // Kvitteringen ejes af brugerne: overvågningen ændrer kun status til Løst.
        if (dto.Status == IncidentStatus.Resolved)
        {
            entity.Status = IncidentStatus.Resolved;
        }

        foreach (var endpoint in dto.Endpoints)
        {
            var existing = entity.Endpoints.FirstOrDefault(x => x.Interface == endpoint.Interface);
            if (existing is null)
            {
                existing = new IncidentEndpoint { Interface = endpoint.Interface };
                entity.Endpoints.Add(existing);
            }

            existing.State = endpoint.State;
            existing.Status = endpoint.Status;
            existing.Reason = endpoint.Reason;
            existing.Message = Truncate(SecretRedactor.Redact(endpoint.Message), IncidentEndpointConfiguration.MessageLength);
            existing.FirstFailedAt = endpoint.FirstFailedAt;
            existing.LastFailedAt = endpoint.LastFailedAt;
            existing.RecoveredAt = endpoint.RecoveredAt;
        }
    }

    public static IncidentEvent ToEntity(this NewIncidentEventDto dto, Guid incidentId) => new()
    {
        IncidentId = incidentId,
        At = dto.At,
        Kind = dto.Kind,
        Text = Truncate(SecretRedactor.Redact(dto.Text), IncidentEventConfiguration.TextLength)!,
        Actor = Truncate(dto.Actor, IncidentConfiguration.ActorLength),
        ActorId = dto.ActorId
    };

    public static OutboxEvent ToEntity(this NewOutboxEventDto dto, Guid incidentId, Guid? serviceId) => new()
    {
        Type = dto.Type,
        IncidentId = incidentId,
        ServiceId = serviceId,
        DedupKey = OutboxDedupKey(incidentId, dto.Type),
        OccurredAt = dto.OccurredAt,
        Payload = Truncate(SecretRedactor.Redact(dto.Payload), OutboxEventConfiguration.PayloadLength)!
    };

    public static string? Truncate(string? value, int length) =>
        value is null ? null : value.Length <= length ? value : value[..(length - 1)] + "…";
}
