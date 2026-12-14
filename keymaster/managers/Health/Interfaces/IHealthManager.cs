using keymaster.Managers.Health.Dtos;

namespace keymaster.Managers.Health.Interfaces;

public interface IHealthManager
{
    /// <summary>Databasen kan nås og er migreret, og overvågningen giver hjerteslag, når den skal køre i denne instans.</summary>
    Task<ReadinessDto> GetReadinessAsync(CancellationToken cancellationToken = default);

    /// <summary>Overvågningen har givet hjerteslag inden for MonitoringSettings.HeartbeatStaleAfter (fra en vilkårlig instans).</summary>
    Task<bool> IsMonitorAliveAsync(CancellationToken cancellationToken = default);
}
