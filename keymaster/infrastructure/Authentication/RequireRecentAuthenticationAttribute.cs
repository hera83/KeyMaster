using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Routing;

namespace keymaster.Infrastructure.Authentication;

/// <summary>
/// Kritiske handlinger kræver, at brugeren har logget ind eller bekræftet sin identitet inden for Security:ReauthenticationMinutes (15).
/// Ellers sendes brugeren til Bekræft din identitet (/Account/Reauthenticate) og bagefter tilbage:
/// en GET til samme side, en POST til <see cref="ReturnAction"/> (eller samme adresse), hvor brugeren gentager handlingen.
/// Kører efter authorization-middlewaren, så rollen er allerede kontrolleret.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequireRecentAuthenticationAttribute : Attribute, IAuthorizationFilter
{
    /// <summary>Action i samme controller, som en POST sender tilbage til, fx Index for en slet-knap på listen. Standard: samme adresse som GET.</summary>
    public string? ReturnAction { get; set; }

    /// <summary>Tag route-værdien id med til <see cref="ReturnAction"/>, fx fra /Users/ResetTwoFactor/{id} til /Users/Edit/{id}.</summary>
    public bool KeepId { get; set; }

    /// <summary>
    /// En POST med et lokalt returnUrl i query-strengen sendes tilbage dertil i stedet for til <see cref="ReturnAction"/>,
    /// når samme handling bruges fra flere sider (fx Skift overvågningsnøgle fra Overblik og fanen MCP).
    /// </summary>
    public bool AllowReturnUrl { get; set; }

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var user = context.HttpContext.User;
        if (context.Result is not null || user.Identity?.IsAuthenticated != true)
        {
            return;
        }

        var services = context.HttpContext.RequestServices;
        var settings = services.GetRequiredService<MfaSettings>();
        var now = services.GetRequiredService<TimeProvider>().GetUtcNow();
        if (IsRecent(user, settings.ReauthenticationWindow, now))
        {
            return;
        }

        var request = context.HttpContext.Request;
        if (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method))
        {
            context.Result = new RedirectToActionResult("Reauthenticate", "Account",
                new { returnUrl = (request.PathBase + request.Path + request.QueryString).ToString() });
            return;
        }

        var url = services.GetRequiredService<IUrlHelperFactory>().GetUrlHelper(context);
        var routeValues = KeepId && context.RouteData.Values.TryGetValue("id", out var id) ? new { id } : null;
        var queryReturnUrl = AllowReturnUrl ? request.Query["returnUrl"].ToString() : null;
        var returnUrl = !string.IsNullOrEmpty(queryReturnUrl) && url.IsLocalUrl(queryReturnUrl)
            ? queryReturnUrl
            : (ReturnAction is null ? null : url.Action(ReturnAction, routeValues)) ?? (request.PathBase + request.Path).ToString();
        context.Result = new RedirectToActionResult("Reauthenticate", "Account", new { returnUrl, repeat = true });
    }

    /// <summary>Loggede brugeren ind eller bekræftede sin identitet inden for vinduet?</summary>
    public static bool IsRecent(ClaimsPrincipal user, TimeSpan window, DateTimeOffset now) =>
        UserPrincipalFactory.GetAuthenticatedAt(user) is { } authenticatedAt &&
        authenticatedAt <= now.AddMinutes(1) &&
        now - authenticatedAt <= window;
}
