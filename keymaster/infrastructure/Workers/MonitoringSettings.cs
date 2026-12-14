using keymaster.Data.Models;
using keymaster.Infrastructure.Settings;

namespace keymaster.Infrastructure.Workers;

/// <summary>
/// Overvågningen: Monitoring:MaxParallel (8) og Monitoring:BatchSize (50) fra konfigurationen, retention og standardintervallerne
/// for nye kontroller fra systemindstillingerne (Administration → Generelt, læses ved hvert kald). Resten er faste værdier.
/// </summary>
public class MonitoringSettings
{
    private readonly SystemSettingsProvider settings;

    public MonitoringSettings(IConfiguration configuration, SystemSettingsProvider settings)
    {
        this.settings = settings;
        MaxParallel = Math.Clamp(configuration.GetValue("Monitoring:MaxParallel", DefaultMaxParallel), 1, 64);
        BatchSize = Math.Clamp(configuration.GetValue("Monitoring:BatchSize", DefaultBatchSize), 1, 500);
    }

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

    public int MaxParallel { get; }
    public int BatchSize { get; }

    /// <summary>Rå målinger og timeaggregater gemmes i så mange dage.</summary>
    public int RawRetentionDays => settings.Current.RawRetentionDays;

    /// <summary>Døgnaggregater gemmes i så mange dage.</summary>
    public int AggregateRetentionDays => settings.Current.AggregateRetentionDays;

    /// <summary>Intervallet for en ny kontrol af slagsen. Eksisterende kontroller har deres egne Kontrolindstillinger.</summary>
    public int DefaultIntervalSeconds(MonitorCheckKind kind) => settings.Current.DefaultIntervalSeconds(kind);

    /// <summary>True, når hjerteslaget er friskt nok til, at overvågningen kører.</summary>
    public static bool IsAlive(DateTime? beatAt, DateTime now) => beatAt is { } at && now - at <= HeartbeatStaleAfter;
}
