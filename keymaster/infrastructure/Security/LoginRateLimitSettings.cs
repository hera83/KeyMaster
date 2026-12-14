namespace keymaster.Infrastructure.Security;

/// <summary>
/// Begrænsning af login (sektionen Security:LoginRateLimit). To grænser:
/// alle login-forsøg pr. IP-adresse (ASP.NET Core's rate limiter) og mislykkede forsøg pr. brugernavn (<see cref="LoginThrottle"/>).
/// </summary>
public class LoginRateLimitSettings
{
    public const string Section = "Security:LoginRateLimit";
    public const string PolicyName = "login";

    /// <summary>Login-forsøg pr. IP-adresse i vinduet.</summary>
    public int PerIpPermitLimit { get; set; } = 20;

    public int PerIpWindowSeconds { get; set; } = 60;

    /// <summary>Mislykkede forsøg pr. brugernavn i vinduet. Derefter afvises brugernavnet, også med den rigtige adgangskode, til vinduet er gået.</summary>
    public int PerUserFailureLimit { get; set; } = 5;

    public int PerUserWindowSeconds { get; set; } = 900;

    public static LoginRateLimitSettings From(IConfiguration configuration)
    {
        var settings = configuration.GetSection(Section).Get<LoginRateLimitSettings>() ?? new LoginRateLimitSettings();
        settings.PerIpPermitLimit = Math.Max(1, settings.PerIpPermitLimit);
        settings.PerIpWindowSeconds = Math.Max(1, settings.PerIpWindowSeconds);
        settings.PerUserFailureLimit = Math.Max(1, settings.PerUserFailureLimit);
        settings.PerUserWindowSeconds = Math.Max(1, settings.PerUserWindowSeconds);
        return settings;
    }
}
