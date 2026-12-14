using System.Linq.Expressions;
using keymaster.Data.Configurations;
using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Repositories.MaintenanceWindows.Dtos;

namespace keymaster.Repositories.MaintenanceWindows.Mappers;

public static class MaintenanceWindowMapper
{
    public static readonly Expression<Func<MaintenanceWindow, MaintenanceWindowDto>> ToDtoExpression = x => new MaintenanceWindowDto
    {
        Id = x.Id,
        Scope = x.Scope,
        Environment = x.Environment,
        ServiceId = x.ServiceId,
        ServiceName = x.Service == null ? null : x.Service.Name,
        ServiceEnvironment = x.Service == null ? null : x.Service.Environment,
        StartAt = x.StartAt,
        EndAt = x.EndAt,
        Reason = x.Reason,
        CreatedBy = x.CreatedBy,
        CreatedAt = x.CreatedAt,
        EndedEarlyAt = x.EndedEarlyAt,
        EndedEarlyBy = x.EndedEarlyBy
    };

    public static MaintenanceWindow ToEntity(this CreateMaintenanceWindowDto dto)
    {
        var reason = SecretRedactor.Redact(dto.Reason.Trim());
        return new MaintenanceWindow
        {
            Scope = dto.Scope,
            Environment = dto.Scope == AlarmScope.Environment ? dto.Environment : null,
            ServiceId = dto.Scope == AlarmScope.Service ? dto.ServiceId : null,
            StartAt = dto.StartAt,
            EndAt = dto.EndAt,
            Reason = reason.Length <= MaintenanceWindowConfiguration.ReasonLength ? reason : reason[..MaintenanceWindowConfiguration.ReasonLength],
            CreatedBy = dto.CreatedBy.Length <= IncidentConfiguration.ActorLength ? dto.CreatedBy : dto.CreatedBy[..IncidentConfiguration.ActorLength],
            CreatedById = dto.CreatedById
        };
    }
}
