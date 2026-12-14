using System.Linq.Expressions;
using keymaster.Data.Configurations;
using keymaster.Data.Models;
using keymaster.Repositories.WorkerHeartbeats.Dtos;

namespace keymaster.Repositories.WorkerHeartbeats.Mappers;

public static class WorkerHeartbeatMapper
{
    public static readonly Expression<Func<WorkerHeartbeat, WorkerHeartbeatDto>> ToDtoExpression = x => new WorkerHeartbeatDto
    {
        Name = x.Name,
        Instance = x.Instance,
        StartedAt = x.StartedAt,
        BeatAt = x.BeatAt
    };

    public static WorkerHeartbeat ToEntity(string name, string instance, DateTime startedAt, DateTime beatAt) => new()
    {
        Name = name,
        Instance = Truncate(instance, WorkerHeartbeatConfiguration.InstanceLength),
        StartedAt = startedAt,
        BeatAt = beatAt
    };

    public static string Truncate(string value, int length) => value.Length <= length ? value : value[..length];
}
