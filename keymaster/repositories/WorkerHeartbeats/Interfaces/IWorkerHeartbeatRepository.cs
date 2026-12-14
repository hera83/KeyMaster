using keymaster.Repositories.WorkerHeartbeats.Dtos;

namespace keymaster.Repositories.WorkerHeartbeats.Interfaces;

public interface IWorkerHeartbeatRepository
{
    /// <summary>Gemmer et hjerteslag for jobbet name (opretter rækken første gang). Den seneste instans vinder.</summary>
    Task BeatAsync(string name, string instance, DateTime startedAt, DateTime beatAt, CancellationToken cancellationToken = default);

    /// <summary>Det seneste hjerteslag, eller null, hvis jobbet aldrig har kørt.</summary>
    Task<WorkerHeartbeatDto?> GetAsync(string name, CancellationToken cancellationToken = default);
}
