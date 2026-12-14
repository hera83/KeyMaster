using keymaster.Repositories.SyncRuns.Dtos;

namespace keymaster.Repositories.SyncRuns.Interfaces;

public interface ISyncRunRepository
{
    /// <summary>Opretter rækken med udfaldet Running.</summary>
    Task<SyncRunDto> StartAsync(StartSyncRunDto dto, CancellationToken cancellationToken = default);

    /// <summary>Afslutter synkroniseringen. False, hvis rækken ikke findes.</summary>
    Task<bool> CompleteAsync(Guid id, CompleteSyncRunDto dto, CancellationToken cancellationToken = default);

    /// <summary>De seneste synkroniseringer for servicen, nyeste først.</summary>
    Task<List<SyncRunDto>> GetRecentAsync(Guid serviceId, int count, CancellationToken cancellationToken = default);
}
