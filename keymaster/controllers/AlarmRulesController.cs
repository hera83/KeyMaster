using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Authentication;
using keymaster.Infrastructure.TagHelpers;
using keymaster.Managers.Alarms.Dtos;
using keymaster.Managers.Alarms.Interfaces;
using keymaster.Managers.Incidents;
using keymaster.ViewModels.AlarmRules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace keymaster.Controllers;

/// <summary>
/// Alarmregler: én standardregel pr. hændelsestype for alle services og egne regler for miljøer og services (den mest
/// specifikke gælder). Kun administratorer, og ændringer kræver genbekræftelse. AlarmManager skriver i revisionsloggen.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public class AlarmRulesController(IAlarmManager alarmManager, ServiceAccess serviceAccess) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View((await alarmManager.GetRulesAsync(cancellationToken)).ToIndexAlarmRulesViewModel());

    [HttpGet]
    [RequireRecentAuthentication]
    public async Task<IActionResult> Create(AlarmEventType? eventType, Guid? serviceId, CancellationToken cancellationToken)
    {
        var type = eventType is { } value && value != AlarmEventType.MonitoringNotRunning ? value : AlarmEventType.EndpointDown;
        var rules = await alarmManager.GetRulesAsync(cancellationToken);
        var template = rules.FirstOrDefault(x => x.EventType == type && x.Scope == AlarmScope.All) ?? IncidentRules.DefaultRule(type);
        var model = template.ToCreateAlarmRulesViewModel(serviceId);
        model.FillOptions(await alarmManager.GetServicesAsync(await serviceAccess.GetAsync(User, cancellationToken), cancellationToken));
        return View(model);
    }

    [HttpPost]
    [RequireRecentAuthentication]
    public async Task<IActionResult> Create(CreateAlarmRulesViewModel model, CancellationToken cancellationToken)
    {
        if (model.Scope == AlarmScope.All)
        {
            ModelState.AddModelError(nameof(model.Scope), "Standardreglen for alle services findes allerede. Ret den i stedet.");
        }

        if (ModelState.IsValid)
        {
            var result = await alarmManager.CreateRuleAsync(model.ToSaveAlarmRuleDto(), cancellationToken);
            if (result.Result == AlarmActionResult.Success)
            {
                TempData.SetSuccess("Alarmreglen er oprettet. Den gælder fra næste evaluering.");
                return RedirectToAction(nameof(Index));
            }

            AddError(result, "Der findes allerede en regel for hændelsen og det valgte miljø eller den valgte service. Ret den i stedet.");
        }

        model.FillOptions(await alarmManager.GetServicesAsync(await serviceAccess.GetAsync(User, cancellationToken), cancellationToken));
        return View(model);
    }

    [HttpGet]
    [RequireRecentAuthentication]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var rule = await alarmManager.GetRuleAsync(id, cancellationToken);
        return rule is null ? NotFound() : View(rule.ToEditAlarmRulesViewModel());
    }

    [HttpPost]
    [RequireRecentAuthentication]
    public async Task<IActionResult> Edit(Guid id, EditAlarmRulesViewModel model, CancellationToken cancellationToken)
    {
        var rule = await alarmManager.GetRuleAsync(id, cancellationToken);
        if (rule is null)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var result = await alarmManager.UpdateRuleAsync(id, model.ToSaveAlarmRuleDto(), model.ConcurrencyStamp, cancellationToken);
            if (result.Result == AlarmActionResult.NotFound)
            {
                return NotFound();
            }

            if (result.Result == AlarmActionResult.Success)
            {
                TempData.SetSuccess("Alarmreglen er gemt. Den gælder fra næste evaluering.");
                return RedirectToAction(nameof(Index));
            }

            AddError(result, "Reglen er ændret af en anden, siden du åbnede den. Åbn den igen, og gentag ændringen.");
        }

        return View(model.Refill(rule));
    }

    /// <summary>Sletter en regel for et miljø eller en service. Bekræftelsesdialogen kræver en begrundelse.</summary>
    [HttpPost]
    [RequireRecentAuthentication(ReturnAction = nameof(Index))]
    public async Task<IActionResult> Delete(Guid id, [FromForm(Name = ConfirmTagHelper.ReasonField)] string? reason, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 3)
        {
            TempData.SetError("Reglen blev ikke slettet, fordi begrundelsen mangler.");
            return RedirectToAction(nameof(Index));
        }

        var result = await alarmManager.DeleteRuleAsync(id, reason.Trim(), cancellationToken);
        switch (result.Result)
        {
            case AlarmActionResult.NotFound:
                return NotFound();
            case AlarmActionResult.Protected:
                TempData.SetError("Standardreglen for alle services kan ikke slettes. Slå den fra i stedet.");
                break;
            default:
                TempData.SetSuccess("Alarmreglen er slettet. Den næste mere generelle regel gælder nu.");
                break;
        }

        return RedirectToAction(nameof(Index));
    }

    private void AddError(AlarmActionResultDto result, string conflictMessage)
    {
        if (result.Result == AlarmActionResult.Invalid)
        {
            ModelState.AddModelError(result.Field ?? string.Empty, result.Message ?? "Ugyldig værdi.");
        }
        else
        {
            ModelState.AddModelError(string.Empty, conflictMessage);
        }
    }
}
