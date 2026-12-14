namespace keymaster.Extensions;

public static class StringExtensions
{
    /// <summary>Initialer til avataren: første bogstav i de to første ord, fx "Drift Et" → "DE".</summary>
    public static string Initials(this string? value)
    {
        var words = (value ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var initials = string.Concat(words.Take(2).Select(word => char.ToUpperInvariant(word[0])));
        return initials.Length > 0 ? initials : "?";
    }

    /// <summary>Afkorter til højst maxLength tegn.</summary>
    public static string Truncate(this string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];
}
