namespace keymaster.Infrastructure.Workers;

/// <summary>
/// Baggrundsjobbene: Workers:Enabled (standard true) og Sync:IntervalSeconds (standard 3600, mindst 60).
/// Med Workers:Enabled = false kører appen kun som web-instans, fx når en anden instans kører baggrundsjobbene.
/// </summary>
public class WorkerSettings
{
    public const int DefaultSyncIntervalSeconds = 3600;
    public const int MinSyncIntervalSeconds = 60;

    public bool Enabled { get; init; } = true;

    public int SyncIntervalSeconds { get; init; } = DefaultSyncIntervalSeconds;

    /// <summary>Hvor ofte en aktiv services nøgler synkroniseres.</summary>
    public TimeSpan SyncInterval => TimeSpan.FromSeconds(SyncIntervalSeconds);

    public static WorkerSettings From(IConfiguration configuration) => new()
    {
        Enabled = configuration.GetValue("Workers:Enabled", true),
        SyncIntervalSeconds = Math.Max(MinSyncIntervalSeconds, configuration.GetValue("Sync:IntervalSeconds", DefaultSyncIntervalSeconds))
    };
}
