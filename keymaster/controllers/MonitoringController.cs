using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Authentication;
using keymaster.Infrastructure.Time;
using keymaster.Managers.Monitoring.Dtos;
using keymaster.Managers.Monitoring.Interfaces;
using keymaster.ViewModels.Monitoring;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace keymaster.Controllers;

/// <summary>
/// Overvågningen af services: siden Overvågning, servicens faner REST API og Overvågning, Kør test nu og Kontrolindstillinger.
/// Visning kræver login og adgang til servicen. Kør test nu og Kontrolindstillinger kræver Administrator eller Drift
/// (Operations) og adgang til servicen. MonitoringManager skriver handlingerne i revisionsloggen.
/// </summary>
public class MonitoringController(
    IMonitoringManager monitoringManager,
    ServiceAccess serviceAccess,
    IAuthorizationService authorizationService,
    DisplayTimeZone displayTimeZone) : Controller
{
    public const int PageSize = 50;

    [HttpGet]
    public async Task<IActionResult> Index(
        string? q, ServiceEnvironment? environment, MonitorStatus? status, CancellationToken cancellationToken, int page = 1)
    {
        var access = await serviceAccess.GetAsync(User, cancellationToken);
        var query = MonitoringViewModelMapper.ToOverviewQueryDto(q, environment, status, page, PageSize, access);
        var overview = await monitoringManager.GetOverviewAsync(query, cancellationToken);
        var hasAnyAccess = access.AllServices || access.Environments.Count > 0 || access.ServiceIds.Count > 0;
        return View(overview.ToIndexMonitoringViewModel(query, hasAnyAccess, displayTimeZone));
    }

    /// <summary>Servicens side, fanen Overvågning.</summary>
    [HttpGet]
    public async Task<IActionResult> Service(Guid id, CancellationToken cancellationToken)
    {
        var (monitoring, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        return View(monitoring!.ToServiceMonitoringViewModel(await CanOperateAsync(), displayTimeZone));
    }

    /// <summary>Servicens side, fanen REST API.</summary>
    [HttpGet]
    public async Task<IActionResult> Rest(Guid id, CancellationToken cancellationToken)
    {
        var (monitoring, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        return View(monitoring!.ToRestMonitoringViewModel(await CanOperateAsync(), await IsAdministratorAsync()));
    }

    /// <summary>Kør test nu: kører servicens kontroller med det samme. returnUrl sender tilbage til en lokal side (fx fanen REST API).</summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.Operations)]
    public async Task<IActionResult> Run(Guid id, [FromForm] string? returnUrl, CancellationToken cancellationToken)
    {
        var (_, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        var result = await monitoringManager.RunNowAsync(id, cancellationToken);
        if (result.Result == RunChecksResult.NotFound)
        {
            return NotFound();
        }

        var (success, message) = MonitoringViewModelMapper.ToRunMessage(result);
        if (success)
        {
            TempData.SetSuccess(message);
        }
        else
        {
            TempData.SetError(message);
        }

        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Service), new { id });
    }

    /// <summary>Kontrolindstillinger for servicens kontroller. kind vælger den kontrol, formularen viser.</summary>
    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.Operations)]
    public async Task<IActionResult> Settings(Guid id, MonitorCheckKind? kind, CancellationToken cancellationToken)
    {
        var (monitoring, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        return View(monitoring!.ToSettingsMonitoringViewModel(kind ?? MonitorCheckKind.KeyController));
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.Operations)]
    public async Task<IActionResult> Settings(
        Guid id, [Bind(Prefix = "Form")] CheckSettingsFormViewModel form, CancellationToken cancellationToken)
    {
        var (monitoring, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        var kind = form.Kind is { } selected && Enum.IsDefined(selected) ? selected : MonitorCheckKind.KeyController;
        if (!ModelState.IsValid)
        {
            return View(monitoring!.ToSettingsMonitoringViewModel(kind, form));
        }

        var result = await monitoringManager.UpdateCheckSettingsAsync(id, kind, form.ToMonitorCheckSettingsDto(), cancellationToken);
        switch (result.Result)
        {
            case UpdateCheckSettingsResult.NotFound:
                return NotFound();
            case UpdateCheckSettingsResult.Invalid:
                foreach (var (field, message) in result.Errors)
                {
                    ModelState.AddModelError($"Form.{field}", message);
                }

                return View(monitoring!.ToSettingsMonitoringViewModel(kind, form));
            case UpdateCheckSettingsResult.Unchanged:
                TempData.SetSuccess($"{kind.GetDisplayName()}: ingen ændringer.");
                break;
            default:
                TempData.SetSuccess($"{kind.GetDisplayName()}: indstillingerne er gemt. Kontrollen kører inden for et minut.");
                break;
        }

        return RedirectToAction(nameof(Settings), new { id, kind });
    }

    private async Task<(ServiceMonitoringDto? Monitoring, IActionResult? Denied)> GetAuthorizedAsync(Guid id, CancellationToken cancellationToken)
    {
        var monitoring = await monitoringManager.GetServiceMonitoringAsync(id, cancellationToken);
        if (monitoring is null)
        {
            return (null, NotFound());
        }

        var service = monitoring.Service;
        var access = await authorizationService.AuthorizeAsync(
            User, new ServiceResource(service.Id, service.Environment), AuthorizationPolicies.ServiceAccess);
        return access.Succeeded ? (monitoring, null) : (null, Forbid());
    }

    private async Task<bool> CanOperateAsync() =>
        (await authorizationService.AuthorizeAsync(User, AuthorizationPolicies.Operations)).Succeeded;

    private async Task<bool> IsAdministratorAsync() =>
        (await authorizationService.AuthorizeAsync(User, AuthorizationPolicies.AdminOnly)).Succeeded;
}
