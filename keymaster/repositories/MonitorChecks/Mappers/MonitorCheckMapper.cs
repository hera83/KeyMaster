using System.Linq.Expressions;
using keymaster.Data.Configurations;
using keymaster.Data.Models;
using keymaster.Repositories.MonitorChecks.Dtos;

namespace keymaster.Repositories.MonitorChecks.Mappers;

public static class MonitorCheckMapper
{
    public static readonly Expression<Func<MonitorCheck, MonitorCheckDto>> ToDtoExpression = x => new MonitorCheckDto
    {
        Id = x.Id,
        ServiceId = x.ServiceId,
        Kind = x.Kind,
        Enabled = x.Enabled,
        IntervalSeconds = x.IntervalSeconds,
        TimeoutSeconds = x.TimeoutSeconds,
        ExpectedStatus = x.ExpectedStatus,
        DegradedThresholdMs = x.DegradedThresholdMs,
        Path = x.Path,
        NextRunAt = x.NextRunAt,
        LeaseOwner = x.LeaseOwner,
        LeaseExpiresAt = x.LeaseExpiresAt,
        LastRunAt = x.LastRunAt,
        LastStatus = x.LastStatus,
        LastReason = x.LastReason,
        LastMessage = x.LastMessage,
        LastHttpStatus = x.LastHttpStatus,
        LastDurationMs = x.LastDurationMs,
        LastSuccessAt = x.LastSuccessAt,
        ConsecutiveFailures = x.ConsecutiveFailures,
        ConsecutiveSuccesses = x.ConsecutiveSuccesses,
        CertificateNotAfter = x.CertificateNotAfter
    };

    private static readonly Func<MonitorCheck, MonitorCheckDto> CompiledToDto = ToDtoExpression.Compile();

    public static MonitorCheckDto ToDto(this MonitorCheck entity) => CompiledToDto(entity);

    public static readonly Expression<Func<MonitorResult, MonitorResultDto>> ToResultDtoExpression = x => new MonitorResultDto
    {
        Id = x.Id,
        CheckId = x.CheckId,
        ServiceId = x.ServiceId,
        Kind = x.Kind,
        StartedAt = x.StartedAt,
        DurationMs = x.DurationMs,
        Status = x.Status,
        Reason = x.Reason,
        HttpStatus = x.HttpStatus,
        Message = x.Message,
        ProtocolVersion = x.ProtocolVersion,
        CertificateNotAfter = x.CertificateNotAfter,
        Manual = x.Manual
    };

    public static readonly Expression<Func<MonitorAggregate, MonitorAggregateDto>> ToAggregateDtoExpression = x => new MonitorAggregateDto
    {
        CheckId = x.CheckId,
        ServiceId = x.ServiceId,
        Kind = x.Kind,
        Period = x.Period,
        PeriodStart = x.PeriodStart,
        Total = x.Total,
        Online = x.Online,
        Degraded = x.Degraded,
        Failed = x.Failed,
        Unknown = x.Unknown,
        Timeouts = x.Timeouts,
        SuccessDurationMsSum = x.SuccessDurationMsSum,
        SuccessDurationMsMax = x.SuccessDurationMsMax
    };

    public static MonitorCheck ToEntity(this NewMonitorCheckDto dto) => new()
    {
        ServiceId = dto.ServiceId,
        Kind = dto.Kind,
        Enabled = true,
        IntervalSeconds = dto.IntervalSeconds,
        TimeoutSeconds = dto.TimeoutSeconds,
        ExpectedStatus = dto.ExpectedStatus,
        DegradedThresholdMs = dto.DegradedThresholdMs,
        NextRunAt = dto.NextRunAt
    };

    public static MonitorResult ToResultEntity(this CompleteMonitorCheckDto dto, Guid checkId, Guid serviceId, MonitorCheckKind kind) => new()
    {
        CheckId = checkId,
        ServiceId = serviceId,
        Kind = kind,
        StartedAt = dto.StartedAt,
        DurationMs = dto.DurationMs,
        Status = dto.Status,
        Reason = dto.Reason,
        HttpStatus = dto.HttpStatus,
        Message = Truncate(dto.Message, MonitorResultConfiguration.MessageLength),
        ProtocolVersion = Truncate(dto.ProtocolVersion, MonitorResultConfiguration.ProtocolVersionLength),
        CertificateNotAfter = dto.CertificateNotAfter,
        Manual = dto.Manual
    };

    public static MonitorAggregate ToEntity(this MonitorAggregateDto dto) => new()
    {
        CheckId = dto.CheckId,
        ServiceId = dto.ServiceId,
        Kind = dto.Kind,
        Period = dto.Period,
        PeriodStart = dto.PeriodStart,
        Total = dto.Total,
        Online = dto.Online,
        Degraded = dto.Degraded,
        Failed = dto.Failed,
        Unknown = dto.Unknown,
        Timeouts = dto.Timeouts,
        SuccessDurationMsSum = dto.SuccessDurationMsSum,
        SuccessDurationMsMax = dto.SuccessDurationMsMax
    };

    public static string? Truncate(string? value, int length) =>
        value is null || value.Length <= length ? value : value[..(length - 1)] + "…";
}
