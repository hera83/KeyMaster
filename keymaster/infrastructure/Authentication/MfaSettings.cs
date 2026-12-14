using keymaster.Data.Models;

namespace keymaster.Infrastructure.Authentication;

/// <summary>Totrinsbekræftelse og genbekræftelse (sektionen Security). Flyttes til siden Sikkerhed i step 17.</summary>
public class MfaSettings
{
    public const string Section = "Security";

    /// <summary>Administrator og API-administrator skal bruge totrinsbekræftelse og tilmelde sig ved næste login.</summary>
    public bool RequireMfaForPrivilegedRoles { get; set; } = true;

    /// <summary>Hvor længe et login eller en genbekræftelse gælder for kritiske handlinger.</summary>
    public int ReauthenticationMinutes { get; set; } = 15;

    public TimeSpan ReauthenticationWindow => TimeSpan.FromMinutes(ReauthenticationMinutes);

    /// <summary>Skal en bruger med rollen bruge totrinsbekræftelse?</summary>
    public bool IsRequiredFor(UserRole role) =>
        RequireMfaForPrivilegedRoles && role is UserRole.Administrator or UserRole.ApiAdministrator;

    public static MfaSettings From(IConfiguration configuration)
    {
        var settings = configuration.GetSection(Section).Get<MfaSettings>() ?? new MfaSettings();
        settings.ReauthenticationMinutes = Math.Clamp(settings.ReauthenticationMinutes, 1, 1440);
        return settings;
    }
}
