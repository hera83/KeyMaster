namespace keymaster.Extensions;

public static class DateTimeExtensions
{
    /// <summary>
    /// Tidspunktet som UTC. Lokal tid regnes om, og tid uden zone (fx fra en service, der gemmer UTC i SQLite og sender
    /// den uden Z) regnes som UTC.
    /// </summary>
    public static DateTime AsUtc(this DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    public static DateTime? AsUtc(this DateTime? value) => value?.AsUtc();
}
