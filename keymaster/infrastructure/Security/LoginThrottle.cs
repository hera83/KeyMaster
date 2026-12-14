using System.Threading.RateLimiting;

namespace keymaster.Infrastructure.Security;

/// <summary>
/// Mislykkede login-forsøg pr. brugernavn (singleton, i hukommelsen). Bygget på .NET's rate limiter med et fast vindue pr. brugernavn.
/// Brugernavnet sammenlignes uden forskel på store og små bogstaver, ligesom ved login.
/// </summary>
public sealed class LoginThrottle(LoginRateLimitSettings settings) : IDisposable
{
    private readonly PartitionedRateLimiter<string> failures = PartitionedRateLimiter.Create<string, string>(userName =>
        RateLimitPartition.GetFixedWindowLimiter(userName, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = settings.PerUserFailureLimit,
            Window = TimeSpan.FromSeconds(settings.PerUserWindowSeconds),
            QueueLimit = 0,
            AutoReplenishment = true
        }));

    /// <summary>Er grænsen for mislykkede forsøg nået for brugernavnet?</summary>
    public bool IsBlocked(string userName)
    {
        // 0 permits spørger kun, om der er flere tilbage, uden at bruge nogen.
        using var lease = failures.AttemptAcquire(Normalize(userName), 0);
        return !lease.IsAcquired;
    }

    /// <summary>Registrerer et mislykket forsøg.</summary>
    public void RegisterFailure(string userName)
    {
        using var lease = failures.AttemptAcquire(Normalize(userName));
    }

    public void Dispose() => failures.Dispose();

    private static string Normalize(string userName) => userName.Trim().ToUpperInvariant();
}
