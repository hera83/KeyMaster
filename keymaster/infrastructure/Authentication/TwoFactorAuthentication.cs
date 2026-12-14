using System.Security.Claims;
using keymaster.Repositories.Users.Dtos;
using Microsoft.AspNetCore.Authentication;

namespace keymaster.Infrastructure.Authentication;

/// <summary>
/// Mellemtrin-cookien i login med totrinsbekræftelse. Den viser kun, at adgangskoden var rigtig, giver ingen adgang til KeyMaster
/// og gælder i 5 minutter. Først når koden (eller tilmeldingen) er i orden, logges brugeren ind med den almindelige cookie.
/// </summary>
public static class TwoFactorAuthentication
{
    public const string Scheme = "KeyMaster.TwoFactor";
    public const string CookieName = "keymaster.2fa";
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

    /// <summary>Brugeren har totrinsbekræftelse og skal skrive en kode.</summary>
    public const string VerifyStep = "verify";

    /// <summary>Brugerens rolle kræver totrinsbekræftelse, og brugeren skal tilmelde sig, før login er færdigt.</summary>
    public const string EnrollStep = "enroll";

    private const string StepClaim = "two_factor_step";
    private const string RememberMeClaim = "remember_me";

    public static Task SignInAsync(HttpContext context, UserDto user, string step, bool rememberMe)
    {
        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.UserName),
            new Claim(UserClaimTypes.SecurityStamp, user.SecurityStamp.ToString()),
            new Claim(StepClaim, step),
            new Claim(RememberMeClaim, rememberMe ? "true" : "false")
        ], Scheme);

        return context.SignInAsync(Scheme, new ClaimsPrincipal(identity), new AuthenticationProperties { IsPersistent = false });
    }

    /// <summary>Mellemtrinnet, hvis cookien findes, er gyldig og gælder det trin, siden hører til. Ellers null.</summary>
    public static async Task<TwoFactorLoginState?> ReadAsync(HttpContext context, string step)
    {
        var result = await context.AuthenticateAsync(Scheme);
        var principal = result.Succeeded ? result.Principal : null;
        if (principal is null ||
            principal.FindFirstValue(StepClaim) != step ||
            UserPrincipalFactory.GetUserId(principal) is not { } userId ||
            !Guid.TryParse(principal.FindFirstValue(UserClaimTypes.SecurityStamp), out var stamp))
        {
            return null;
        }

        return new TwoFactorLoginState
        {
            UserId = userId,
            UserName = principal.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
            SecurityStamp = stamp,
            Step = step,
            RememberMe = principal.FindFirstValue(RememberMeClaim) == "true"
        };
    }

    public static Task SignOutAsync(HttpContext context) => context.SignOutAsync(Scheme);
}
