using keymaster.Infrastructure.Time;

namespace keymaster.Managers.Notifications;

/// <summary>
/// Planen for påmindelser om en nøgles udløb. Rene funktioner uden database, så reglerne kan testes alene.
/// <para>
/// Udløbsdatoen er den sidste dato, nøglen virker, i KeyMasters tidszone (<see cref="DisplayTimeZone.ValidThrough"/>). En
/// påmindelse N dage før sendes kl. 08:00 lokal tid (tidspunktet kan ændres under Administration → Generelt) på udløbsdatoen minus N dage. Mailen ved udløb sendes på selve
/// udløbstidspunktet. Sommertid håndteres af tidszonen: 08:00 er 07:00 UTC om vinteren og 06:00 UTC om sommeren.
/// </para>
/// <para>
/// Kun det aktuelle trin sendes: det seneste trin, der er nået. Påmindelser gælder kun før udløbet, og mailen ved udløb kun
/// i 7 dage efter. Starter KeyMaster efter en pause, eller oprettes en nøgle tæt på udløbet, kommer der derfor én mail og
/// ikke alle de trin, der er passeret (A16).
/// </para>
/// </summary>
public static class ExpirySchedule
{
    /// <summary>Standardtidspunktet. Det aktuelle står under Administration → Generelt (MailSettings.ReminderTime).</summary>
    public static readonly TimeOnly ReminderTime = new(8, 0);

    /// <summary>Hvor længe efter udløbet mailen ved udløb stadig sendes.</summary>
    public static readonly TimeSpan ExpiredGrace = TimeSpan.FromDays(7);

    public const int MinDays = 1;
    public const int MaxDays = 365;
    public const int MaxSteps = 10;

    /// <summary>Alle trin for en nøgle, sorteret efter tidspunkt. Trin, der ville komme efter udløbet, udelades.</summary>
    public static List<ExpiryStep> Steps(DateTime expiresAtUtc, IEnumerable<int> reminderDays, bool notifyOnExpiry, DisplayTimeZone timeZone, TimeOnly? reminderTime = null)
    {
        var expiresAt = DisplayTimeZone.AsUtc(expiresAtUtc);
        var validThrough = timeZone.ValidThrough(expiresAt)!.Value;
        List<ExpiryStep> steps = [];
        foreach (var days in reminderDays.Where(x => x is >= MinDays and <= MaxDays).Distinct())
        {
            var dueAt = LocalToUtc(validThrough.AddDays(-days), reminderTime ?? ReminderTime, timeZone);
            if (dueAt < expiresAt)
            {
                steps.Add(new ExpiryStep(days, dueAt));
            }
        }

        if (notifyOnExpiry)
        {
            steps.Add(new ExpiryStep(null, expiresAt));
        }

        return steps.OrderBy(x => x.DueAt).ThenByDescending(x => x.DaysBefore ?? -1).ToList();
    }

    /// <summary>Det trin, der skal sendes nu, eller null. Se reglerne i klassens beskrivelse.</summary>
    public static ExpiryStep? Current(DateTime expiresAtUtc, IEnumerable<int> reminderDays, bool notifyOnExpiry, DateTime nowUtc, DisplayTimeZone timeZone, TimeOnly? reminderTime = null)
    {
        var expiresAt = DisplayTimeZone.AsUtc(expiresAtUtc);
        var now = DisplayTimeZone.AsUtc(nowUtc);
        var current = Steps(expiresAt, reminderDays, notifyOnExpiry, timeZone, reminderTime).LastOrDefault(x => x.DueAt <= now);
        return current switch
        {
            null => null,
            { IsExpiry: true } when now - expiresAt > ExpiredGrace => null,
            { IsExpiry: false } when now >= expiresAt => null,
            _ => current
        };
    }

    /// <summary>Det næste trin efter nu, eller null.</summary>
    public static ExpiryStep? Next(DateTime expiresAtUtc, IEnumerable<int> reminderDays, bool notifyOnExpiry, DateTime nowUtc, DisplayTimeZone timeZone, TimeOnly? reminderTime = null) =>
        Steps(expiresAtUtc, reminderDays, notifyOnExpiry, timeZone, reminderTime).FirstOrDefault(x => x.DueAt > DisplayTimeZone.AsUtc(nowUtc));

    /// <summary>Hele dage fra i dag til udløbsdatoen i KeyMasters tidszone. 0 på selve datoen og efter udløbet.</summary>
    public static int DaysRemaining(DateTime expiresAtUtc, DateTime nowUtc, DisplayTimeZone timeZone) =>
        Math.Max(0, timeZone.ValidThrough(expiresAtUtc)!.Value.DayNumber - timeZone.Today(nowUtc).DayNumber);

    /// <summary>
    /// Dedup-nøglen for et trin: "key:{id}:r{revision}:{trin}". Revisionen skifter, når udløbet ændres, så en fornyet nøgle får
    /// nye påmindelser, og de gamle annulleres.
    /// </summary>
    public static string DedupKey(Guid keyId, int revision, ExpiryStep step) => $"key:{keyId:N}:r{revision}:{step.Code}";

    /// <summary>Et lokalt tidspunkt på datoen i UTC. Findes tidspunktet ikke (sommertid), bruges tidspunktet en time senere.</summary>
    public static DateTime LocalToUtc(DateOnly date, TimeOnly time, DisplayTimeZone timeZone)
    {
        var local = date.ToDateTime(time);
        if (timeZone.TimeZone.IsInvalidTime(local))
        {
            local = local.AddHours(1);
        }

        return timeZone.ToUtc(local);
    }
}
