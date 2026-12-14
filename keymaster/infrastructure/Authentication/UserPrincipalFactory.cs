using System.Security.Claims;
using keymaster.Data.Models;
using keymaster.Repositories.Users.Dtos;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace keymaster.Infrastructure.Authentication;

public static class UserPrincipalFactory
{
    public static ClaimsPrincipal Create(UserDto user)
    {
        List<Claim> claims =
        [
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.UserName),
            new(UserClaimTypes.DisplayName, user.DisplayName),
            new(UserClaimTypes.SecurityStamp, user.SecurityStamp.ToString()),
            new(ClaimTypes.Role, user.Role.ToString())
        ];

        return new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    }

    public static Guid? GetUserId(ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    /// <summary>Rollen fra rolle-claimet, eller null for anonyme og ukendte roller.</summary>
    public static UserRole? GetRole(ClaimsPrincipal principal) =>
        Enum.TryParse<UserRole>(principal.FindFirstValue(ClaimTypes.Role), out var role) && Enum.IsDefined(role) ? role : null;
}
