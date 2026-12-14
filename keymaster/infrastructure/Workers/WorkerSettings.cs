using keymaster.Infrastructure.Settings;

namespace keymaster.Infrastructure.Workers;

/// <summary>
/// Baggrundsjobbene: Workers:Enabled (standard true) fra konfigurationen og synkroniseringens interval fra systemindstillingerne
/// (Administration → Generelt, standard Sync:IntervalSeconds = 3600, 60-86400, læses ved hvert kald).
/// Med Workers:Enabled = false kører appen kun som web-instans, fx når en anden instans kører baggrundsjobbene.
/// </summary>
public class WorkerSettings(IConfiguration configuration, SystemSettingsProvider settings)
{
    public bool Enabled { get; } = IsEnabled(configuration);

    public int SyncIntervalSeconds => settings.Current.SyncIntervalSeconds;

    /// <summary>Hvor ofte en aktiv services nøgler synkroniseres.</summary>
    public TimeSpan SyncInterval => TimeSpan.FromSeconds(SyncIntervalSeconds);

    /// <summary>Workers:Enabled. Læses af Program.cs, før baggrundsjobbene registreres.</summary>
    public static bool IsEnabled(IConfiguration configuration) => configuration.GetValue("Workers:Enabled", true);
}
