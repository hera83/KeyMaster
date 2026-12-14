using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using keymaster.Infrastructure.Settings;

namespace keymaster.Infrastructure.Time;

/// <summary>
/// Tidszonen, som tidspunkter vises i (KeyMaster:TimeZone, standard Europe/Copenhagen), uanset serverens egen tidszone.
/// Alle tidspunkter gemmes i UTC. Kun visningen og planlægning på et bestemt klokkeslæt bruger tidszonen.
/// I appen kommer tidszonen fra systemindstillingerne (Administration → Generelt), så en ændring slår igennem uden genstart.
/// </summary>
public class DisplayTimeZone
{
    public const string DefaultId = "Europe/Copenhagen";
    public const string DateFormat = "dd.MM.yyyy";
    public const string TimeFormat = "HH:mm";
    public const string DateTimeFormat = "dd.MM.yyyy HH:mm";
    public const string FullFormat = "dd.MM.yyyy HH:mm:ss";

    private readonly Func<TimeZoneInfo> source;
    private readonly Func<string> idSource;

    /// <summary>En fast tidszone fra KeyMaster:TimeZone (bruges af tests og rene funktioner). Kaster, når den ikke findes.</summary>
    public DisplayTimeZone(IConfiguration configuration)
    {
        var id = configuration["KeyMaster:TimeZone"];
        var name = string.IsNullOrWhiteSpace(id) ? DefaultId : id.Trim();
        var zone = Find(name);
        source = () => zone;
        idSource = () => name;
    }

    /// <summary>Tidszonen fra systemindstillingerne. Den læses ved hvert kald, så en ændring gælder med det samme.</summary>
    public DisplayTimeZone(SystemSettingsProvider settings)
    {
        source = () => settings.Current.TimeZone;
        idSource = () => settings.Current.TimeZoneId;
    }

    public TimeZoneInfo TimeZone => source();

    /// <summary>Navnet, som det står i konfigurationen (IANA), til visning.</summary>
    public string Id => idSource();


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

    /// <summary>Finder en tidszone ud fra et IANA-navn (eller et Windows-navn). False, når den ikke findes på serveren.</summary>
    public static bool TryFind(string? id, [NotNullWhen(true)] out TimeZoneInfo? zone)
    {
        zone = null;
        if (string.IsNullOrWhiteSpace(id) || id.Length > 100)
        {
            return false;
        }

        if (TimeZoneInfo.TryFindSystemTimeZoneById(id, out zone))
        {
            return true;
        }

        return TimeZoneInfo.TryConvertIanaIdToWindowsId(id, out var windowsId) && TimeZoneInfo.TryFindSystemTimeZoneById(windowsId, out zone);
    }

    private static TimeZoneInfo Find(string id)
    {
        if (TryFind(id, out var zone))
        {
            return zone;
        }

        throw new InvalidOperationException($"Tidszonen '{id}' i KeyMaster:TimeZone findes ikke. Brug et IANA-navn som Europe/Copenhagen eller UTC.");
    }
}
