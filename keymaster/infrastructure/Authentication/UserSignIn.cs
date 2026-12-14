using keymaster.Repositories.Users.Dtos;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace keymaster.Infrastructure.Authentication;

/// <summary>Udsteder login-cookien. Alle steder, der logger en bruger ind (igen), går herigennem.</summary>
public static class UserSignIn
{
    public static Task SignInAsync(HttpContext context, UserDto user, string authenticationMethod, DateTimeOffset authenticatedAt, bool persistent) =>
        context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            UserPrincipalFactory.Create(user, authenticationMethod, authenticatedAt),
            new AuthenticationProperties { IsPersistent = persistent });

    /// <summary>
    /// Udsteder en ny cookie til den indloggede bruger (fx efter en ny security stamp eller en genbekræftelse) og bevarer "Husk mig".
    /// Den nuværende cookie læses fra resultatet af requestens authentication og ikke ved at validere den igen, for stampen kan lige være skiftet.
    /// </summary>
    public static Task RefreshAsync(HttpContext context, UserDto user, string authenticationMethod, DateTimeOffset authenticatedAt)
    {
        var persistent = context.Features.Get<IAuthenticateResultFeature>()?.AuthenticateResult?.Properties?.IsPersistent ?? false;
        return SignInAsync(context, user, authenticationMethod, authenticatedAt, persistent);
    }
}
