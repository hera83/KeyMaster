using keymaster.Infrastructure.Settings;

namespace keymaster.Infrastructure.Workers;

/// <summary>
/// Mailkøen: Mail:BatchSize (mails pr. tik, standard 20, 1-200) og Notifications:ExpiryIntervalSeconds fra konfigurationen,
/// KeyMasters adresse til links og instansnavnet fra systemindstillingerne (Administration → Generelt, læses ved hvert kald)
/// og de faste værdier: tik, lease, timeout og antal forsøg.
/// </summary>
public class MailSettings
{
    public const int DefaultBatchSize = 20;
    public const int MaxBatchSize = 200;

    /// <summary>Højst så mange forsøg, før en mail bliver Opgivet (dead-letter).</summary>
    public const int MaxAttempts = 5;

    /// <summary>Hvor ofte MailQueueWorker kigger efter forfaldne mails.</summary>
    public static readonly TimeSpan Tick = TimeSpan.FromSeconds(10);

    /// <summary>Hvor længe en claimet mail er låst til instansen. Udløber den, kan en anden instans tage mailen.</summary>
    public static readonly TimeSpan Lease = TimeSpan.FromMinutes(2);

    /// <summary>Timeout for hele afsendelsen af én mail (forbindelse, TLS, login og DATA).</summary>
    public static readonly TimeSpan SendTimeout = TimeSpan.FromSeconds(30);

    public const int DefaultExpiryIntervalSeconds = 600;
    public const int MinExpiryIntervalSeconds = 60;
    public const int MaxExpiryIntervalSeconds = 86400;

    /// <summary>Hvor ofte outboxen (hændelser og nøglehændelser) gøres til mails.</summary>
    public static readonly TimeSpan OutboxTick = TimeSpan.FromSeconds(10);

    /// <summary>Hændelser i outboxen pr. gennemløb.</summary>
    public const int OutboxBatchSize = 50;

    private readonly SystemSettingsProvider settings;

    public MailSettings(IConfiguration configuration, SystemSettingsProvider settings)
    {
        this.settings = settings;
        BatchSize = Math.Clamp(configuration.GetValue("Mail:BatchSize", DefaultBatchSize), 1, MaxBatchSize);
        ExpiryInterval = TimeSpan.FromSeconds(Math.Clamp(
            configuration.GetValue("Notifications:ExpiryIntervalSeconds", DefaultExpiryIntervalSeconds),
            MinExpiryIntervalSeconds, MaxExpiryIntervalSeconds));
    }

    /// <summary>KeyMasters adresse uden / til sidst, fx https://keymaster.example.com, eller null.</summary>
    public string? BaseUrl => settings.Current.BaseUrl;

    /// <summary>Instansnavnet, som mails er sendt af (variablen appName).</summary>
    public string AppName => settings.Current.InstanceName;

    public int BatchSize { get; }

    /// <summary>Hvor ofte påmindelserne om udløb planlægges (Notifications:ExpiryIntervalSeconds, standard 10 minutter).</summary>
    public TimeSpan ExpiryInterval { get; }

    /// <summary>Klokkeslættet i KeyMasters tidszone, påmindelser om udløb sendes på (standard 08:00).</summary>
    public TimeOnly ReminderTime => settings.Current.ReminderTime;

    /// <summary>Et link til en side i KeyMaster, fx /Alarms/Details/{id}, eller null, når KeyMasters adresse ikke er sat.</summary>
    public string? Link(string path) => BaseUrl is { } baseUrl ? baseUrl + "/" + path.TrimStart('/') : null;
}
