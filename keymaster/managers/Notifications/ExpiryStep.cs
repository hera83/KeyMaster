namespace keymaster.Managers.Notifications;

/// <summary>
/// Ét trin i påmindelserne om en nøgles udløb. DaysBefore er antal dage før udløbsdatoen. Null er mailen ved selve udløbet.
/// DueAt er tidspunktet i UTC, hvor trinnet sendes.
/// </summary>
public sealed record ExpiryStep(int? DaysBefore, DateTime DueAt)
{
    public bool IsExpiry => DaysBefore is null;

    /// <summary>Den del af dedup-nøglen, der beskriver trinnet ("d30" eller "expired").</summary>
    public string Code => DaysBefore is { } days ? $"d{days}" : "expired";
}
