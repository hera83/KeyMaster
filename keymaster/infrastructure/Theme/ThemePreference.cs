namespace keymaster.Infrastructure.Theme;

/// <summary>Brugerens tema (lyst, mørkt eller system) gemmes i en cookie, og layoutet sætter data-theme på serveren.</summary>
public static class ThemePreference
{
    public const string CookieName = "keymaster.theme";

    public const string Light = "light";
    public const string Dark = "dark";
    public const string System = "system";

    public static readonly string[] All = [Light, Dark, System];

    public static bool IsValid(string? value) => value is not null && All.Contains(value);

    /// <summary>Temaet fra cookien, ellers standardtemaet fra Administration → Generelt (ellers system).</summary>
    public static string FromRequest(HttpRequest request, string? defaultTheme = null)
    {
        var value = request.Cookies[CookieName];
        return IsValid(value) ? value! : IsValid(defaultTheme) ? defaultTheme! : System;
    }

    public static string DisplayName(string theme) => theme switch
    {
        Light => "Lyst",
        Dark => "Mørkt",
        _ => "System"
    };

    public static string Icon(string theme) => theme switch
    {
        Light => "sun",
        Dark => "moon",
        _ => "monitor"
    };
}
