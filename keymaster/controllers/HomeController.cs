using System.Diagnostics;
using keymaster.Data.Models;
using keymaster.Infrastructure.Authentication;
using keymaster.Infrastructure.Settings;
using keymaster.Infrastructure.Time;
using keymaster.Managers.Dashboard.Dtos;
using keymaster.Managers.Dashboard.Interfaces;
using keymaster.ViewModels.Home;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace keymaster.Controllers;

/// <summary>
/// Dashboardet (forsiden) og fejl- og statussiderne. Dashboardet viser kun services, nøgler og hændelser, brugeren har adgang
/// til (ServiceAccess), og mailkøen kun for Drift og Administrator (Operations). Live henter den del, der opdateres, igen.
/// </summary>
public class HomeController(
    IDashboardManager dashboardManager,
    ServiceAccess serviceAccess,
    IAuthorizationService authorizationService,
    DisplayTimeZone displayTimeZone,
    SystemSettingsProvider settings) : Controller
{
    /// <summary>Headeren, som Live svarer med, så dashboard.js kan se, at svaret er partialet (og ikke fx login-siden).</summary>
    public const string PartialHeader = "X-KeyMaster-Partial";

    [HttpGet]
    public async Task<IActionResult> Index(
        ServiceEnvironment? environment, string? group, int? window, string? period, CancellationToken cancellationToken)
    {
        var (query, normalizedPeriod) = await QueryAsync(environment, group, window, period, cancellationToken);
        var dashboard = await dashboardManager.GetAsync(query, cancellationToken);
        return View(dashboard.ToIndexHomeViewModel(query, normalizedPeriod, await HasPolicyAsync(AuthorizationPolicies.AdminOnly), displayTimeZone));
    }

    /// <summary>Den del af dashboardet, som dashboard.js henter hvert 30. sekund med de samme filtre.</summary>
    [HttpGet]
    public async Task<IActionResult> Live(
        ServiceEnvironment? environment, string? group, int? window, string? period, CancellationToken cancellationToken)
    {
        var (query, _) = await QueryAsync(environment, group, window, period, cancellationToken);
        var dashboard = await dashboardManager.GetAsync(query, cancellationToken);
        Response.Headers[PartialHeader] = "dashboard";
        return PartialView("_Dashboard", dashboard.ToDashboardHomeViewModel(query, displayTimeZone));
    }

    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorHomeViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });

    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    public IActionResult Status(int id) => View(new StatusHomeViewModel { StatusCode = id });

    private async Task<(DashboardQueryDto Query, string Period)> QueryAsync(
        ServiceEnvironment? environment, string? group, int? window, string? period, CancellationToken cancellationToken)
    {
        var access = await serviceAccess.GetAsync(User, cancellationToken);
        var normalizedPeriod = HomeViewModelMapper.NormalizePeriod(period);
        var query = HomeViewModelMapper.ToDashboardQueryDto(
            access, environment, group, HomeViewModelMapper.NormalizeWindow(window, settings.Current.DashboardExpiryWindowDays), normalizedPeriod,
            await HasPolicyAsync(AuthorizationPolicies.Operations));
        return (query, normalizedPeriod);
    }

    private async Task<bool> HasPolicyAsync(string policy) =>
        (await authorizationService.AuthorizeAsync(User, policy)).Succeeded;
}
