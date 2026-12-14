using System.Linq.Expressions;
using keymaster.Data.Configurations;
using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Repositories.AuditEntries.Dtos;

namespace keymaster.Repositories.AuditEntries.Mappers;

public static class AuditEntryMapper
{
    public static readonly Expression<Func<AuditEntry, AuditEntryDto>> ToDtoExpression = x => new AuditEntryDto
    {
        Id = x.Id,
        OccurredAt = x.OccurredAt,
        ActorId = x.ActorId,
        ActorName = x.ActorName,
        Action = x.Action,
        TargetType = x.TargetType,
        TargetId = x.TargetId,
        TargetName = x.TargetName,
        ServiceId = x.ServiceId,
        ServiceName = x.ServiceName,
        Environment = x.Environment,
        CorrelationId = x.CorrelationId,
        Result = x.Result,
        Reason = x.Reason,
        Changes = x.Changes
    };

    private static readonly Func<AuditEntry, AuditEntryDto> CompiledToDto = ToDtoExpression.Compile();

    public static AuditEntryDto ToDto(this AuditEntry entity) => CompiledToDto(entity);

    /// <summary>Redigerer secrets i alle fritekstfelter og afkorter til kolonnernes længde.</summary>
    public static AuditEntry ToEntity(this CreateAuditEntryDto dto, DateTime occurredAt) => new()
    {
        OccurredAt = occurredAt,
        ActorId = dto.ActorId,
        ActorName = Clean(dto.ActorName, AuditEntryConfiguration.ActorNameLength) ?? string.Empty,
        Action = dto.Action.Truncate(AuditEntryConfiguration.ActionLength),
        TargetType = Clean(dto.TargetType, AuditEntryConfiguration.TargetTypeLength),
        TargetId = Clean(dto.TargetId, AuditEntryConfiguration.TargetIdLength),
        TargetName = Clean(dto.TargetName, AuditEntryConfiguration.TargetNameLength),
        ServiceId = dto.ServiceId,
        ServiceName = Clean(dto.ServiceName, AuditEntryConfiguration.ServiceNameLength),
        Environment = Clean(dto.Environment, AuditEntryConfiguration.EnvironmentLength),
        CorrelationId = Clean(dto.CorrelationId, AuditEntryConfiguration.CorrelationIdLength),
        Result = dto.Result,
        Reason = Clean(dto.Reason, AuditEntryConfiguration.ReasonLength),
        Changes = Clean(dto.Changes, AuditEntryConfiguration.ChangesLength)
    };

    private static string? Clean(string? value, int maxLength) =>
        string.IsNullOrWhiteSpace(value) ? null : SecretRedactor.Redact(value.Trim()).Truncate(maxLength);
}
