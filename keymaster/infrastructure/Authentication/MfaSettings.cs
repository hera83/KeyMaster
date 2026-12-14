using keymaster.Data.Models;
using keymaster.Infrastructure.Settings;

namespace keymaster.Infrastructure.Authentication;

/// <summary>
/// Totrinsbekræftelse og genbekræftelse. Værdierne kommer fra systemindstillingerne (Administration → Sikkerhed, standard fra
/// Security:RequireMfaForPrivilegedRoles og Security:ReauthenticationMinutes) og læses ved hvert kald.
/// </summary>
public class MfaSettings(SystemSettingsProvider settings)
{
    /// <summary>Administrator og API-administrator skal bruge totrinsbekræftelse og tilmelde sig ved næste login.</summary>
    public bool RequireMfaForPrivilegedRoles => settings.Current.RequireMfaForPrivilegedRoles;

    /// <summary>Hvor længe et login eller en genbekræftelse gælder for kritiske handlinger.</summary>
    public int ReauthenticationMinutes => settings.Current.ReauthenticationMinutes;

    public TimeSpan ReauthenticationWindow => TimeSpan.FromMinutes(ReauthenticationMinutes);

    /// <summary>Skal en bruger med rollen bruge totrinsbekræftelse?</summary>
    public bool IsRequiredFor(UserRole role) => IsPrivileged(role) && RequireMfaForPrivilegedRoles;

    /// <summary>Rollerne, kravet gælder for.</summary>
    public static bool IsPrivileged(UserRole role) => role is UserRole.Administrator or UserRole.ApiAdministrator;
}
