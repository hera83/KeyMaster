using System.Linq.Expressions;
using keymaster.Data.Configurations;
using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Repositories.SyncRuns.Dtos;

namespace keymaster.Repositories.SyncRuns.Mappers;

public static class SyncRunMapper
{
    public static readonly Expression<Func<SyncRun, SyncRunDto>> ToDtoExpression = x => new SyncRunDto
    {
        Id = x.Id,
        ServiceId = x.ServiceId,
        Trigger = x.Trigger,
        StartedAt = x.StartedAt,
        CompletedAt = x.CompletedAt,
        Outcome = x.Outcome,
        ErrorCode = x.ErrorCode,
        ErrorMessage = x.ErrorMessage,
        CorrelationId = x.CorrelationId,
        KeyCount = x.KeyCount,
        AddedCount = x.AddedCount,
        UpdatedCount = x.UpdatedCount,
        RemovedCount = x.RemovedCount,
        DurationMs = x.DurationMs
    };

    private static readonly Func<SyncRun, SyncRunDto> CompiledToDto = ToDtoExpression.Compile();

    public static SyncRunDto ToDto(this SyncRun entity) => CompiledToDto(entity);

    public static SyncRun ToEntity(this StartSyncRunDto dto) => new()
    {
        ServiceId = dto.ServiceId,
        Trigger = dto.Trigger,
        StartedAt = dto.StartedAt,
        Outcome = SyncRunOutcome.Running,
        CorrelationId = dto.CorrelationId?.Truncate(SyncRunConfiguration.CorrelationIdLength)
    };

    public static void ApplyTo(this CompleteSyncRunDto dto, SyncRun entity)
    {
        entity.CompletedAt = dto.CompletedAt;
        entity.Outcome = dto.Outcome;
        entity.ErrorCode = dto.ErrorCode?.Truncate(SyncRunConfiguration.ErrorCodeLength);
        entity.ErrorMessage = dto.ErrorMessage is null ? null : SecretRedactor.Redact(dto.ErrorMessage).Truncate(SyncRunConfiguration.ErrorMessageLength);
        entity.KeyCount = dto.KeyCount;
        entity.AddedCount = dto.AddedCount;
        entity.UpdatedCount = dto.UpdatedCount;
        entity.RemovedCount = dto.RemovedCount;
        entity.DurationMs = dto.DurationMs;
    }
}
