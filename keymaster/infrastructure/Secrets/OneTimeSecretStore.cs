using System.Collections.Concurrent;
using System.Security.Cryptography;
using keymaster.Services.KeyController;

namespace keymaster.Infrastructure.Secrets;

/// <summary>
/// Engangsvisning af rå nøgler fra Opret og Rotér. Efter POST ligger nøglen kun her i hukommelsen, bundet til brugeren,
/// i højst <see cref="Lifetime"/>, og den fjernes, første gang den hentes. Så kan siden vises efter en redirect
/// (Post/Redirect/Get), uden at nøglen nogensinde skrives til disk, database, cookie, TempData eller log.
/// Singleton. Kører KeyMaster på flere web-instanser, skal de have sticky sessions.
/// </summary>
public sealed class OneTimeSecretStore(TimeProvider timeProvider)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(2);

    private readonly ConcurrentDictionary<string, OneTimeSecret> entries = new(StringComparer.Ordinal);

    /// <summary>Gemmer nøglen og returnerer et tilfældigt token til visningssiden.</summary>
    public string Put(Guid userId, KeySecret value, Guid keyId, string keyName, string serviceSummary, bool isRotation)
    {
        Purge();
        var token = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));
        entries[token] = new OneTimeSecret(userId, value, keyId, keyName, serviceSummary, isRotation, timeProvider.GetUtcNow() + Lifetime);
        return token;
    }

    /// <summary>
    /// Henter og fjerner nøglen. Null, hvis tokenet er ukendt, udløbet eller allerede vist. Hører tokenet til en anden bruger,
    /// returneres null, og nøglen bliver liggende til den rigtige bruger.
    /// </summary>
    public OneTimeSecret? Take(string? token, Guid userId)
    {
        Purge();
        if (string.IsNullOrEmpty(token) || !entries.TryGetValue(token, out var entry) || entry.UserId != userId)
        {
            return null;
        }

        return entries.TryRemove(new KeyValuePair<string, OneTimeSecret>(token, entry)) && entry.ExpiresAt > timeProvider.GetUtcNow()
            ? entry
            : null;
    }

    /// <summary>Antal nøgler, der venter (til tests).</summary>
    public int Count => entries.Count;

    private void Purge()
    {
        var now = timeProvider.GetUtcNow();
        foreach (var (token, entry) in entries)
        {
            if (entry.ExpiresAt <= now)
            {
                entries.TryRemove(new KeyValuePair<string, OneTimeSecret>(token, entry));
            }
        }
    }
}
