namespace keymaster.Managers.Mail;

/// <summary>
/// Ventetiden før næste forsøg efter en midlertidig fejl: 1 minut, 5 minutter, 30 minutter og 2 timer plus op til 20 %
/// tilfældig jitter, så mange mails ikke prøves igen på samme sekund.
/// </summary>
public static class MailBackoff
{
    public static readonly TimeSpan[] Delays =
    [
        TimeSpan.FromMinutes(1),
        TimeSpan.FromMinutes(5),
        TimeSpan.FromMinutes(30),
        TimeSpan.FromHours(2)
    ];

    public const double MaxJitter = 0.2;

    /// <summary>Ventetiden efter forsøg nummer attempts (1 = første forsøg). jitter er et tal mellem 0 og 1.</summary>
    public static TimeSpan Delay(int attempts, double jitter)
    {
        var delay = Delays[Math.Clamp(attempts, 1, Delays.Length) - 1];
        return delay + TimeSpan.FromTicks((long)(delay.Ticks * MaxJitter * Math.Clamp(jitter, 0, 1)));
    }
}
