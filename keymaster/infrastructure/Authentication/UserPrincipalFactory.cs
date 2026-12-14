using System.Globalization;
using System.Security.Claims;
using keymaster.Data.Models;
using keymaster.Repositories.Users.Dtos;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace keymaster.Infrastructure.Authentication;

public static class UserPrincipalFactory
{
    /// <param name="authenticationMethod"><see cref="UserClaimTypes.PasswordMethod"/> eller <see cref="UserClaimTypes.MfaMethod"/>.</param>
    /// <param name="authenticatedAt">Tidspunktet for login eller seneste genbekræftelse.</param>
    public static ClaimsPrincipal Create(UserDto user, string authenticationMethod, DateTimeOffset authenticatedAt)
    {
        List<Claim> claims =
        [
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.UserName),
            new(UserClaimTypes.DisplayName, user.DisplayName),
            new(UserClaimTypes.SecurityStamp, user.SecurityStamp.ToString()),
            new(ClaimTypes.Role, user.Role.ToString()),
            new(UserClaimTypes.AuthenticationMethod, authenticationMethod),
            new(UserClaimTypes.AuthenticatedAt, authenticatedAt.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture), ClaimValueTypes.Integer64)
        ];

        return new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    }

    public static Guid? GetUserId(ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    /// <summary>Rollen fra rolle-claimet, eller null for anonyme og ukendte roller.</summary>
    public static UserRole? GetRole(ClaimsPrincipal principal) =>
        Enum.TryParse<UserRole>(principal.FindFirstValue(ClaimTypes.Role), out var role) && Enum.IsDefined(role) ? role : null;

    /// <summary>Loggede brugeren ind med totrinsbekræftelse?</summary>
    public static bool UsedMfa(ClaimsPrincipal principal) =>
        principal.FindFirstValue(UserClaimTypes.AuthenticationMethod) == UserClaimTypes.MfaMethod;

    /// <summary>Tidspunktet for login eller seneste genbekræftelse, eller null (fx en cookie fra før claimet fandtes).</summary>
    public static DateTimeOffset? GetAuthenticatedAt(ClaimsPrincipal principal) =>
        long.TryParse(principal.FindFirstValue(UserClaimTypes.AuthenticatedAt), NumberStyles.None, CultureInfo.InvariantCulture, out var seconds)
            ? DateTimeOffset.FromUnixTimeSeconds(seconds)
            : null;
}
