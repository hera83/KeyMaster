using System.Linq.Expressions;
using keymaster.Data.Configurations;
using keymaster.Data.Models;
using keymaster.Data.Seeds;
using keymaster.Repositories.AlarmRules.Dtos;

namespace keymaster.Repositories.AlarmRules.Mappers;

public static class AlarmRuleMapper
{
    public static readonly Expression<Func<AlarmRule, AlarmRuleDto>> ToDtoExpression = x => new AlarmRuleDto
    {
        Id = x.Id,
        EventType = x.EventType,
        Scope = x.Scope,
        Environment = x.Environment,
        ServiceId = x.ServiceId,
        ServiceName = x.Service == null ? null : x.Service.Name,
        ServiceEnvironment = x.Service == null ? null : x.Service.Environment,
        Priority = x.Priority,
        Enabled = x.Enabled,
        FailureThreshold = x.FailureThreshold,
        RecoveryThreshold = x.RecoveryThreshold,
        EscalateAfterMinutes = x.EscalateAfterMinutes,
        ThresholdDays = x.ThresholdDays,
        Recipients = x.Recipients,
        ConcurrencyStamp = x.ConcurrencyStamp,
        UpdatedAt = x.UpdatedAt
    };

    /// <summary>Nøglen, der gør type og scope unikke: "all", "env:{miljø}" eller "service:{id}".</summary>
    public static string ScopeKey(AlarmScope scope, ServiceEnvironment? environment, Guid? serviceId) => scope switch
    {
        AlarmScope.Environment => $"env:{environment}",
        AlarmScope.Service => $"service:{serviceId:N}",
        _ => AlarmRuleSeeder.AllScopeKey
    };

    public static AlarmRule ToEntity(this SaveAlarmRuleDto dto)
    {
        var entity = new AlarmRule
        {
            EventType = dto.EventType,
            Scope = dto.Scope,
            Environment = dto.Scope == AlarmScope.Environment ? dto.Environment : null,
            ServiceId = dto.Scope == AlarmScope.Service ? dto.ServiceId : null
        };
        entity.ScopeKey = ScopeKey(entity.Scope, entity.Environment, entity.ServiceId);
        dto.ApplyTo(entity);
        return entity;
    }

    public static void ApplyTo(this SaveAlarmRuleDto dto, AlarmRule entity)
    {
        entity.Priority = dto.Priority;
        entity.Enabled = dto.Enabled;
        entity.FailureThreshold = dto.FailureThreshold;
        entity.RecoveryThreshold = dto.RecoveryThreshold;
        entity.EscalateAfterMinutes = dto.EscalateAfterMinutes;
        entity.ThresholdDays = dto.ThresholdDays;
        entity.Recipients = string.IsNullOrWhiteSpace(dto.Recipients) ? null : dto.Recipients.Trim()[..Math.Min(dto.Recipients.Trim().Length, AlarmRuleConfiguration.RecipientsLength)];
    }
}
