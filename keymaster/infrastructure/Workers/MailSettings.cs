namespace keymaster.Infrastructure.Workers;

/// <summary>
/// Mailkøen: KeyMaster:BaseUrl (KeyMasters egen adresse til links i mails, tom: ingen links) og Mail:BatchSize (mails pr.
/// tik, standard 20, 1-200) og de faste værdier: tik, lease, timeout og antal forsøg.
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

    /// <summary>KeyMasters adresse uden / til sidst, fx https://keymaster.example.com, eller null.</summary>
    public string? BaseUrl { get; init; }

    public int BatchSize { get; init; } = DefaultBatchSize;

    public const int DefaultExpiryIntervalSeconds = 600;
    public const int MinExpiryIntervalSeconds = 60;
    public const int MaxExpiryIntervalSeconds = 86400;

    /// <summary>Hvor ofte påmindelserne om udløb planlægges (Notifications:ExpiryIntervalSeconds, standard 10 minutter).</summary>
    public TimeSpan ExpiryInterval { get; init; } = TimeSpan.FromSeconds(DefaultExpiryIntervalSeconds);

    /// <summary>Hvor ofte outboxen (hændelser og nøglehændelser) gøres til mails.</summary>
    public static readonly TimeSpan OutboxTick = TimeSpan.FromSeconds(10);

    /// <summary>Hændelser i outboxen pr. gennemløb.</summary>
    public const int OutboxBatchSize = 50;

    public static MailSettings From(IConfiguration configuration)
    {
        var baseUrl = configuration["KeyMaster:BaseUrl"];
        var valid = Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri) &&
                    (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp) &&
                    string.IsNullOrEmpty(uri.UserInfo) && string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment);
        return new MailSettings
        {
            BaseUrl = valid ? uri!.GetLeftPart(UriPartial.Path).TrimEnd('/') : null,
            BatchSize = Math.Clamp(configuration.GetValue("Mail:BatchSize", DefaultBatchSize), 1, MaxBatchSize),
            ExpiryInterval = TimeSpan.FromSeconds(Math.Clamp(
                configuration.GetValue("Notifications:ExpiryIntervalSeconds", DefaultExpiryIntervalSeconds),
                MinExpiryIntervalSeconds, MaxExpiryIntervalSeconds))
        };
    }

    /// <summary>Et link til en side i KeyMaster, fx /Alarms/Details/{id}, eller null, når KeyMaster:BaseUrl ikke er sat.</summary>
    public string? Link(string path) => BaseUrl is null ? null : BaseUrl + "/" + path.TrimStart('/');
}
