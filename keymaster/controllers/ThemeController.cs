using keymaster.Infrastructure.Theme;
using Microsoft.AspNetCore.Mvc;

namespace keymaster.Controllers;

public class ThemeController : Controller
{
    /// <summary>Gemmer temaet i en cookie og sender brugeren tilbage til siden.</summary>
    [HttpPost]
    public IActionResult Set(string theme, string? returnUrl)
    {
        if (!ThemePreference.IsValid(theme))
        {
            return BadRequest();
        }

        Response.Cookies.Append(ThemePreference.CookieName, theme, new CookieOptions
        {
            MaxAge = TimeSpan.FromDays(365),
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = Request.IsHttps,
            IsEssential = true
        });

        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(HomeController.Index), "Home");
    }
}
