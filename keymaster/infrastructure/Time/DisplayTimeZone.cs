using System.Globalization;

namespace keymaster.Infrastructure.Time;

/// <summary>
/// Tidszonen, som tidspunkter vises i (KeyMaster:TimeZone, standard Europe/Copenhagen), uanset serverens egen tidszone.
/// Alle tidspunkter gemmes i UTC. Kun visningen og planlægning på et bestemt klokkeslæt bruger tidszonen.
/// </summary>
public class DisplayTimeZone
{
    public const string DefaultId = "Europe/Copenhagen";
    public const string DateFormat = "dd.MM.yyyy";
    public const string TimeFormat = "HH:mm";
    public const string DateTimeFormat = "dd.MM.yyyy HH:mm";
    public const string FullFormat = "dd.MM.yyyy HH:mm:ss";

    public DisplayTimeZone(IConfiguration configuration)
    {
        var id = configuration["KeyMaster:TimeZone"];
        TimeZone = Find(string.IsNullOrWhiteSpace(id) ? DefaultId : id.Trim());
    }

    public TimeZoneInfo TimeZone { get; }

    /// <summary>Navnet, som det står i konfigurationen (IANA), til visning.</summary>
    public string Id => TimeZoneInfo.TryConvertWindowsIdToIanaId(TimeZone.Id, out var iana) ? iana : TimeZone.Id;


    /// <summary>Omregner et UTC-tidspunkt. Tidspunkter uden Kind (fx fra SQLite) behandles som UTC.</summary>
    public DateTime ToLocal(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(AsUtc(utc), TimeZone);

    /// <summary>Omregner et lokalt tidspunkt i visningstidszonen til UTC.</summary>
    public DateTime ToUtc(DateTime local) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), TimeZone);

    /// <summary>
    /// Formaterer i visningstidszonen. Formaterne er rent numeriske og formateres med invariant kultur,
    /// for da-DK bruger punktum som tidsseparator, så "HH:mm" ellers ville blive til "12.00".
    /// </summary>
    public string Format(DateTime utc, string format = DateTimeFormat) => ToLocal(utc).ToString(format, CultureInfo.InvariantCulture);

    /// <summary>
    /// Udløbstidspunktet i UTC for en nøgle, der er gyldig til og med datoen: midnat efter datoen i visningstidszonen.
    /// Servicen afviser nøglen fra og med det tidspunkt.
    /// </summary>
    public DateTime EndOfDayUtc(DateOnly validThrough) => ToUtc(validThrough.AddDays(1).ToDateTime(TimeOnly.MinValue));

    /// <summary>Den sidste dato, et udløbstidspunkt (UTC) gælder til og med i visningstidszonen. Null for ingen udløb.</summary>
    public DateOnly? ValidThrough(DateTime? expiresAtUtc) =>
        expiresAtUtc is { } value ? DateOnly.FromDateTime(ToLocal(value).AddTicks(-1)) : null;

    /// <summary>Dags dato i visningstidszonen.</summary>
    public DateOnly Today(DateTime utcNow) => DateOnly.FromDateTime(ToLocal(utcNow));

    public static DateTime AsUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    private static TimeZoneInfo Find(string id)
    {
        if (TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone))
        {
            return zone;
        }

        if (TimeZoneInfo.TryConvertIanaIdToWindowsId(id, out var windowsId) && TimeZoneInfo.TryFindSystemTimeZoneById(windowsId, out zone))
        {
            return zone;
        }

        throw new InvalidOperationException($"Tidszonen '{id}' i KeyMaster:TimeZone findes ikke. Brug et IANA-navn som Europe/Copenhagen eller UTC.");
    }
}
