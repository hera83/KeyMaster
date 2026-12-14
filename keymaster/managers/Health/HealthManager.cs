using keymaster.Extensions;
using keymaster.Infrastructure.Workers;
using keymaster.Managers.Health.Dtos;
using keymaster.Managers.Health.Interfaces;
using keymaster.Repositories.Health.Interfaces;
using keymaster.Repositories.WorkerHeartbeats.Interfaces;

namespace keymaster.Managers.Health;

public class HealthManager(
    IHealthRepository healthRepository,
    IWorkerHeartbeatRepository heartbeatRepository,
    WorkerSettings workerSettings,
    TimeProvider timeProvider) : IHealthManager
{
    public async Task<ReadinessDto> GetReadinessAsync(CancellationToken cancellationToken = default)
    {
        var databaseReady = await healthRepository.IsDatabaseReadyAsync(cancellationToken);
        return new ReadinessDto
        {
            DatabaseReady = databaseReady,
            WorkerRequired = workerSettings.Enabled,
            WorkerAlive = databaseReady && await IsMonitorAliveAsync(cancellationToken)
        };
    }

    public async Task<bool> IsMonitorAliveAsync(CancellationToken cancellationToken = default)
    {
        var beat = await heartbeatRepository.GetAsync(MonitoringSettings.HeartbeatName, cancellationToken);
        return MonitoringSettings.IsAlive(beat?.BeatAt.AsUtc(), timeProvider.GetUtcNow().UtcDateTime);
    }
}
