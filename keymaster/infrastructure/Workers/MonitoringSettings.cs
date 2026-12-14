namespace keymaster.Infrastructure.Workers;

/// <summary>
/// Overvågningen: Monitoring:MaxParallel (8), Monitoring:BatchSize (50), Monitoring:RawRetentionDays (90) og
/// Monitoring:AggregateRetentionDays (365). Resten er faste værdier. Grænserne flyttes til siden Indstillinger i step 17.
/// </summary>
public class MonitoringSettings
{
    public const int DefaultMaxParallel = 8;
    public const int DefaultBatchSize = 50;
    public const int DefaultRawRetentionDays = 90;
    public const int DefaultAggregateRetentionDays = 365;

    /// <summary>Navnet på overvågningens hjerteslag i WorkerHeartbeats.</summary>
    public const string HeartbeatName = "monitor";

    /// <summary>Hvor ofte MonitorSchedulerWorker leder efter forfaldne kontroller.</summary>
    public static readonly TimeSpan TickInterval = TimeSpan.FromSeconds(5);

    /// <summary>Hvor ofte workeren skriver sit hjerteslag.</summary>
    public static readonly TimeSpan HeartbeatInterval = TimeSpan.FromSeconds(30);

    /// <summary>Et hjerteslag, der er ældre end dette, betyder, at overvågningen ikke kører (3 hjerteslag er gået tabt).</summary>
    public static readonly TimeSpan HeartbeatStaleAfter = TimeSpan.FromSeconds(90);

    /// <summary>Hvor ofte MonitorRetentionWorker samler målinger og rydder op.</summary>
    public static readonly TimeSpan RetentionInterval = TimeSpan.FromMinutes(5);

    /// <summary>En måling er forældet (Ukendt), når den er ældre end StaleFactor × kontrollens interval.</summary>
    public const int StaleFactor = 3;

    /// <summary>TLS: et certifikat, der udløber inden for så mange dage, giver Forringet.</summary>
    public const int TlsWarningDays = 14;

    /// <summary>Største tilfældige forsinkelse (jitter) på næste kørsel, så kontrollerne ikke kører samtidig.</summary>
    public static readonly TimeSpan MaxJitter = TimeSpan.FromSeconds(30);

    /// <summary>Leasen dækker kontrollens timeout plus dette, så en hængende instans ikke holder kontrollen for evigt.</summary>
    public static readonly TimeSpan LeaseMargin = TimeSpan.FromSeconds(60);

    public int MaxParallel { get; init; } = DefaultMaxParallel;
    public int BatchSize { get; init; } = DefaultBatchSize;
    public int RawRetentionDays { get; init; } = DefaultRawRetentionDays;
    public int AggregateRetentionDays { get; init; } = DefaultAggregateRetentionDays;

    public static MonitoringSettings From(IConfiguration configuration) => new()
    {
        MaxParallel = Math.Clamp(configuration.GetValue("Monitoring:MaxParallel", DefaultMaxParallel), 1, 64),
        BatchSize = Math.Clamp(configuration.GetValue("Monitoring:BatchSize", DefaultBatchSize), 1, 500),
        RawRetentionDays = Math.Clamp(configuration.GetValue("Monitoring:RawRetentionDays", DefaultRawRetentionDays), 1, 3650),
        AggregateRetentionDays = Math.Clamp(configuration.GetValue("Monitoring:AggregateRetentionDays", DefaultAggregateRetentionDays), 1, 3650)
    };

    /// <summary>True, når hjerteslaget er friskt nok til, at overvågningen kører.</summary>
    public static bool IsAlive(DateTime? beatAt, DateTime now) => beatAt is { } at && now - at <= HeartbeatStaleAfter;
}
