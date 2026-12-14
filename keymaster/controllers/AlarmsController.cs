using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Authentication;
using keymaster.Managers.Incidents.Dtos;
using keymaster.Managers.Incidents.Interfaces;
using keymaster.Repositories.Incidents.Dtos;
using keymaster.ViewModels.Alarms;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace keymaster.Controllers;

/// <summary>
/// Alarmer: hændelser fra overvågningen. Alle, der er logget ind, ser hændelser for de services, de har adgang til, og
/// KeyMasters egne hændelser (fx Overvågningen kører ikke). Kvittering og driftskommentarer kræver Administrator eller Drift
/// (Operations) og adgang til servicen. Hændelser lukkes kun af overvågningen, når endpoints er raske igen.
/// </summary>
public class AlarmsController(
    IIncidentManager incidentManager,
    ServiceAccess serviceAccess,
    IAuthorizationService authorizationService) : Controller
{
    public const int PageSize = 50;

    [HttpGet]
    public async Task<IActionResult> Index(
        string? q, string? status, AlarmEventType? type, ServiceEnvironment? environment, CancellationToken cancellationToken, int page = 1)
    {
        var access = await serviceAccess.GetAsync(User, cancellationToken);
        var statusFilter = AlarmsViewModelMapper.NormalizeStatus(status);
        var search = AlarmsViewModelMapper.ToSearchIncidentsDto(q, statusFilter, type, environment, page, PageSize);
        var list = await incidentManager.SearchAsync(access, search, cancellationToken);
        return View(list.ToIndexAlarmsViewModel(q, statusFilter, type, environment,
            await HasPolicyAsync(AuthorizationPolicies.Operations), await HasPolicyAsync(AuthorizationPolicies.AdminOnly)));
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var (incident, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        var details = await incidentManager.GetDetailsAsync(incident!.Id, cancellationToken);
        if (details is null)
        {
            return NotFound();
        }

        return View(details.ToDetailsAlarmsViewModel(await HasPolicyAsync(AuthorizationPolicies.Operations)));
    }

    /// <summary>Kvittér: en driftsbruger har set hændelsen. Stopper eskalering, men lukker den ikke.</summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.Operations)]
    public async Task<IActionResult> Acknowledge(Guid id, [Bind(Prefix = nameof(DetailsAlarmsViewModel.Acknowledge))] AcknowledgeAlarmsViewModel model, CancellationToken cancellationToken)
    {
        var (incident, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        if (!ModelState.IsValid)
        {
            TempData.SetError(FirstError() ?? "Kommentaren er ikke gyldig.");
            return RedirectToAction(nameof(Details), new { id });
        }

        var result = await incidentManager.AcknowledgeAsync(id, AlarmsViewModelMapper.ToIncidentNoteDto(
            model.Comment, User.Identity?.Name ?? string.Empty, UserPrincipalFactory.GetUserId(User)), cancellationToken);
        switch (result)
        {
            case IncidentActionResult.NotFound:
                return NotFound();
            case IncidentActionResult.NotOpen:
                TempData.SetError($"{AlarmsViewModelMapper.NumberText(incident!.Number)} er allerede kvitteret eller løst.");
                break;
            case IncidentActionResult.Invalid:
                TempData.SetError("Kommentaren er for lang.");
                break;
            default:
                TempData.SetSuccess($"{AlarmsViewModelMapper.NumberText(incident!.Number)} er kvitteret. Eskaleringen er stoppet, og hændelsen lukkes, når endpoints er raske igen.");
                break;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>Tilføjer en driftskommentar til hændelsens tidslinje.</summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.Operations)]
    public async Task<IActionResult> Comment(Guid id, [Bind(Prefix = nameof(DetailsAlarmsViewModel.Comment))] CommentAlarmsViewModel model, CancellationToken cancellationToken)
    {
        var (_, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        if (!ModelState.IsValid)
        {
            TempData.SetError(FirstError() ?? "Kommentaren er ikke gyldig.");
            return RedirectToAction(nameof(Details), new { id });
        }

        var result = await incidentManager.CommentAsync(id, AlarmsViewModelMapper.ToIncidentNoteDto(
            model.Text, User.Identity?.Name ?? string.Empty, UserPrincipalFactory.GetUserId(User)), cancellationToken);
        switch (result)
        {
            case IncidentActionResult.NotFound:
                return NotFound();
            case IncidentActionResult.Invalid:
                TempData.SetError("Skriv en kommentar på højst 1000 tegn.");
                break;
            default:
                TempData.SetSuccess("Kommentaren er tilføjet.");
                break;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>Hændelsen, når brugeren har adgang til dens service. KeyMasters egne hændelser kan alle se.</summary>
    private async Task<(IncidentDto? Incident, IActionResult? Denied)> GetAuthorizedAsync(Guid id, CancellationToken cancellationToken)
    {
        var incident = await incidentManager.GetByIdAsync(id, cancellationToken);
        if (incident is null)
        {
            return (null, NotFound());
        }

        if (incident.ServiceId is not { } serviceId || incident.Environment is not { } environment)
        {
            return (incident, null);
        }

        var access = await authorizationService.AuthorizeAsync(User, new ServiceResource(serviceId, environment), AuthorizationPolicies.ServiceAccess);
        return access.Succeeded ? (incident, null) : (null, Forbid());
    }

    private string? FirstError() =>
        ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));

    private async Task<bool> HasPolicyAsync(string policy) =>
        (await authorizationService.AuthorizeAsync(User, policy)).Succeeded;
}
