using keymaster.Repositories.SystemSettings.Interfaces;

namespace keymaster.Infrastructure.Settings;

/// <summary>
/// Systemindstillingerne (singleton): standarderne fra appsettings med de gemte værdier fra SystemSettings ovenpå, cachet i
/// hukommelsen. <see cref="Current"/> læser aldrig databasen. Cachen læses igen ved opstart, efter hver ændring
/// (<see cref="ReloadAsync"/>) og i baggrunden, når den er ældre end 30 sekunder, så en anden instans også får ændringen.
/// Som OutboundPolicy henter den repositoriet i et nyt scope pr. læsning.
/// </summary>
public sealed class SystemSettingsProvider
{
    public static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(30);

    private readonly IServiceScopeFactory scopeFactory;
    private readonly ILogger<SystemSettingsProvider> logger;
    private readonly SemaphoreSlim reloadLock = new(1, 1);
    private volatile SystemSettingsSnapshot current;
    private long loadedAt;
    private int refreshing;

    public SystemSettingsProvider(IServiceScopeFactory scopeFactory, IConfiguration configuration, ILogger<SystemSettingsProvider> logger)
    {
        this.scopeFactory = scopeFactory;
        this.logger = logger;
        Defaults = SystemSettingCatalog.Defaults(configuration, message => logger.LogWarning("{Message}", message));
        current = SystemSettingsSnapshot.Create(Defaults, new Dictionary<string, string>());
        loadedAt = Environment.TickCount64;
    }

    /// <summary>Standarderne fra appsettings.</summary>
    public IReadOnlyDictionary<string, string> Defaults { get; }

    /// <summary>Kaldes, når en læsning har givet andre værdier end før, fx så login-cookiens indstillinger bygges igen.</summary>
    public event Action? Changed;

    /// <summary>De aktuelle indstillinger fra cachen. Starter en læsning i baggrunden, når cachen er for gammel.</summary>
    public SystemSettingsSnapshot Current
    {
        get
        {
            if (Environment.TickCount64 - Interlocked.Read(ref loadedAt) > RefreshInterval.TotalMilliseconds &&
                Interlocked.CompareExchange(ref refreshing, 1, 0) == 0)
            {
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await ReloadAsync();
                    }
                    catch (Exception ex) when (ex is ObjectDisposedException or OperationCanceledException or InvalidOperationException)
                    {
                        // Appen lukker ned, eller databasen er ikke klar endnu. Cachen bruges, til næste forsøg.
                    }
                    catch (Exception ex)
                    {
                        logger.LogWarning(ex, "System settings could not be reloaded");
                    }
                    finally
                    {
                        Interlocked.Exchange(ref refreshing, 0);
                    }
                });
            }

            return current;
        }
    }

    /// <summary>Læser de gemte indstillinger igen. Kaldes ved opstart og efter hver ændring.</summary>
    public async Task<SystemSettingsSnapshot> ReloadAsync(CancellationToken cancellationToken = default)
    {
        await reloadLock.WaitAsync(cancellationToken);
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var repository = scope.ServiceProvider.GetRequiredService<ISystemSettingRepository>();
            var stored = await repository.GetAllAsync(cancellationToken);
            var next = SystemSettingsSnapshot.Create(Defaults, stored.ToDictionary(x => x.Key, x => x.Value, StringComparer.Ordinal),
                key => logger.LogWarning("The stored system setting {Key} is invalid and is ignored", key));
            var changed = !next.HasSameValues(current);
            current = next;
            Interlocked.Exchange(ref loadedAt, Environment.TickCount64);
            if (changed)
            {
                Changed?.Invoke();
            }

            return next;
        }
        finally
        {
            reloadLock.Release();
        }
    }
}
