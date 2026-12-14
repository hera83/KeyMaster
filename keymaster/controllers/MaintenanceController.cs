using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Authentication;
using keymaster.Infrastructure.TagHelpers;
using keymaster.Infrastructure.Time;
using keymaster.Managers.Alarms.Dtos;
using keymaster.Managers.Alarms.Interfaces;
using keymaster.Repositories.Services.Dtos;
using keymaster.ViewModels.Maintenance;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace keymaster.Controllers;

/// <summary>
/// Vedligeholdelsesvinduer: under et vindue måles der videre, og hændelser åbnes og lukkes som normalt, men der sendes
/// ingen notifikationer. Når vinduet slutter, vurderes hændelserne igen. Alle, der er logget ind, ser vinduerne for de
/// services, de har adgang til. Planlægning og afslutning kræver Administrator eller Drift (Operations) og adgang til
/// det, vinduet gælder. AlarmManager skriver i revisionsloggen.
/// </summary>
public class MaintenanceController(
    IAlarmManager alarmManager,
    ServiceAccess serviceAccess,
    IAuthorizationService authorizationService,
    DisplayTimeZone displayTimeZone,
    TimeProvider timeProvider) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var access = await serviceAccess.GetAsync(User, cancellationToken);
        var list = await alarmManager.GetMaintenanceAsync(access, cancellationToken);
        var canManage = (await authorizationService.AuthorizeAsync(User, AuthorizationPolicies.Operations)).Succeeded;
        return View(list.ToIndexMaintenanceViewModel(canManage));
    }

    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.Operations)]
    public async Task<IActionResult> Create(Guid? serviceId, CancellationToken cancellationToken)
    {
        var access = await serviceAccess.GetAsync(User, cancellationToken);
        var model = MaintenanceViewModelMapper.ToCreateMaintenanceViewModel(
            displayTimeZone.ToLocal(timeProvider.GetUtcNow().UtcDateTime), serviceId, access.AllServices);
        model.FillOptions(access, await alarmManager.GetServicesAsync(access, cancellationToken), displayTimeZone.Id);
        return View(model);
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.Operations)]
    public async Task<IActionResult> Create(CreateMaintenanceViewModel model, CancellationToken cancellationToken)
    {
        var access = await serviceAccess.GetAsync(User, cancellationToken);
        if (ModelState.IsValid && await CheckScopeAsync(model, access, cancellationToken) is { } denied)
        {
            return denied;
        }

        if (ModelState.IsValid)
        {
            var dto = model.ToCreateMaintenanceWindowDto(
                displayTimeZone.ToUtc(model.StartLocal!.Value), displayTimeZone.ToUtc(model.EndLocal!.Value),
                User.Identity?.Name ?? string.Empty, UserPrincipalFactory.GetUserId(User));
            var result = await alarmManager.CreateMaintenanceAsync(dto, cancellationToken);
            if (result.Result == AlarmActionResult.Success)
            {
                TempData.SetSuccess("Vedligeholdelsen er planlagt. Der sendes ingen notifikationer om hændelser, den dækker, mens den varer.");
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(FieldName(result.Field), result.Message ?? "Vinduet er ikke gyldigt.");
        }

        model.FillOptions(access, await alarmManager.GetServicesAsync(access, cancellationToken), displayTimeZone.Id);
        return View(model);
    }

    /// <summary>Afslutter et aktivt vindue nu eller aflyser et planlagt. Bekræftelsesdialogen kræver en begrundelse.</summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.Operations)]
    public async Task<IActionResult> End(Guid id, [FromForm(Name = ConfirmTagHelper.ReasonField)] string? reason, CancellationToken cancellationToken)
    {
        var window = await alarmManager.GetMaintenanceWindowAsync(id, cancellationToken);
        if (window is null)
        {
            return NotFound();
        }

        var access = await serviceAccess.GetAsync(User, cancellationToken);
        if (!await HasScopeAccessAsync(window.Scope, window.Environment, window.ServiceId, window.ServiceEnvironment, access))
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 3)
        {
            TempData.SetError("Vinduet blev ikke afsluttet, fordi begrundelsen mangler.");
            return RedirectToAction(nameof(Index));
        }

        var result = await alarmManager.EndMaintenanceAsync(id, User.Identity?.Name ?? string.Empty, reason.Trim(), cancellationToken);
        switch (result.Result)
        {
            case AlarmActionResult.NotFound:
                return NotFound();
            case AlarmActionResult.AlreadyEnded:
                TempData.SetError("Vinduet er allerede slut.");
                break;
            default:
                TempData.SetSuccess("Vedligeholdelsen er afsluttet. Hændelserne vurderes igen ved næste evaluering.");
                break;
        }

        return RedirectToAction(nameof(Index));
    }

    /// <summary>Kontrollerer, at brugeren må planlægge for det valgte scope. Fejl i valget lægges i ModelState.</summary>
    private async Task<IActionResult?> CheckScopeAsync(CreateMaintenanceViewModel model, ServiceAccessDto access, CancellationToken cancellationToken)
    {
        switch (model.Scope)
        {
            case AlarmScope.All when !access.AllServices:
                ModelState.AddModelError(nameof(model.Scope), "Kun brugere med adgang til alle services kan planlægge vedligeholdelse for alle services.");
                return null;
            case AlarmScope.Environment when model.Environment is null:
                ModelState.AddModelError(nameof(model.Environment), "Vælg et miljø.");
                return null;
            case AlarmScope.Environment when !access.AllServices && !access.Environments.Contains(model.Environment!.Value):
                ModelState.AddModelError(nameof(model.Environment), "Du har ikke adgang til hele miljøet.");
                return null;
            case AlarmScope.Service when model.ServiceId is null:
                ModelState.AddModelError(nameof(model.ServiceId), "Vælg en service.");
                return null;
            case AlarmScope.Service:
                var service = await alarmManager.GetServiceAsync(model.ServiceId!.Value, cancellationToken);
                if (service is null)
                {
                    ModelState.AddModelError(nameof(model.ServiceId), "Servicen findes ikke.");
                    return null;
                }

                return await HasScopeAccessAsync(AlarmScope.Service, null, service.Id, service.Environment, access) ? null : Forbid();
            default:
                return null;
        }
    }

    private async Task<bool> HasScopeAccessAsync(AlarmScope scope, ServiceEnvironment? environment, Guid? serviceId, ServiceEnvironment? serviceEnvironment, ServiceAccessDto access) =>
        scope switch
        {
            AlarmScope.All => access.AllServices,
            AlarmScope.Environment => access.AllServices || (environment is { } env && access.Environments.Contains(env)),
            _ => serviceId is { } id && serviceEnvironment is { } serviceEnv &&
                 (await authorizationService.AuthorizeAsync(User, new ServiceResource(id, serviceEnv), AuthorizationPolicies.ServiceAccess)).Succeeded
        };

    private static string FieldName(string? field) => field switch
    {
        "StartAt" => nameof(CreateMaintenanceViewModel.StartLocal),
        "EndAt" => nameof(CreateMaintenanceViewModel.EndLocal),
        null => string.Empty,
        _ => field
    };
}
