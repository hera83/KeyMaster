using System.Security.Claims;
using keymaster.Repositories.Users.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace keymaster.Infrastructure.Authentication;

/// <summary>
/// Validerer login-cookien ved hvert request: brugeren skal findes, være aktiv og have samme security stamp.
/// Kræver rollen totrinsbekræftelse (Security:RequireMfaForPrivilegedRoles), afvises en cookie fra et login uden kode,
/// så brugeren skal logge ind igen og tilmelde sig.
/// </summary>
public class UserCookieEvents(IUserRepository userRepository, MfaSettings mfaSettings) : CookieAuthenticationEvents
{
    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var userId = context.Principal is null ? null : UserPrincipalFactory.GetUserId(context.Principal);
        var stamp = context.Principal?.FindFirstValue(UserClaimTypes.SecurityStamp);
        var user = userId is null ? null : await userRepository.GetByIdAsync(userId.Value, context.HttpContext.RequestAborted);

        if (user is null || !user.IsActive || user.SecurityStamp.ToString() != stamp ||
            (mfaSettings.IsRequiredFor(user.Role) && !UserPrincipalFactory.UsedMfa(context.Principal!)))
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }
    }
}
