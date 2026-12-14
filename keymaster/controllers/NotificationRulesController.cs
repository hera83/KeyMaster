using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Authentication;
using keymaster.Managers.Notifications.Dtos;
using keymaster.Managers.Notifications.Interfaces;
using keymaster.ViewModels.NotificationRules;
using keymaster.ViewModels.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace keymaster.Controllers;

/// <summary>
/// Fanen Regler under Notifikationer: standarden for mails om nøgler (påmindelser, fornyelse, tilbagekaldelse, modtagere,
/// eskalering og driftsteamet) og listen over services og nøgler med deres egen regel. Administrator og Drift kan se den, og
/// kun en administrator med genbekræftelse kan rette den.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.Operations)]
public class NotificationRulesController(
    INotificationManager notificationManager,
    ServiceAccess serviceAccess,
    IAuthorizationService authorizationService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await BuildAsync(null, cancellationToken));

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [RequireRecentAuthentication(ReturnAction = nameof(Index))]
    public async Task<IActionResult> Index([Bind(Prefix = "Form")] NotificationRuleFormViewModel form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(await BuildAsync(form, cancellationToken));
        }

        var result = await notificationManager.SaveRuleAsync(
            NotificationProfileScope.Global, null, form.ToSaveNotificationRuleDto(), form.ConcurrencyStamp, cancellationToken);
        switch (result.Result)
        {
            case NotificationRuleResult.Success:
                TempData.SetSuccess("Standarden for mails om nøgler er gemt. Påmindelserne er planlagt igen.");
                return RedirectToAction(nameof(Index));
            case NotificationRuleResult.Invalid:
                ModelState.AddModelError($"Form.{result.Field}", result.Message ?? "Ugyldig værdi.");
                break;
            case NotificationRuleResult.NotFound:
                return NotFound();
            default:
                ModelState.AddModelError(string.Empty, "Reglerne er ændret af en anden, siden du åbnede siden. Indlæs siden igen, og gentag ændringen.");
                break;
        }

        return View(await BuildAsync(form, cancellationToken));
    }

    /// <summary>Siden med den gemte regel, eller med formularen igen efter en fejl.</summary>
    private async Task<IndexNotificationRulesViewModel> BuildAsync(NotificationRuleFormViewModel? form, CancellationToken cancellationToken)
    {
        var isAdmin = (await authorizationService.AuthorizeAsync(User, AuthorizationPolicies.AdminOnly)).Succeeded;
        var access = await serviceAccess.GetAsync(User, cancellationToken);
        var overview = await notificationManager.GetOverviewAsync(access, cancellationToken);
        var global = await notificationManager.GetRuleAsync(NotificationProfileScope.Global, null, cancellationToken)
            ?? throw new InvalidOperationException("Den globale mailregel mangler.");
        var model = overview.ToIndexNotificationRulesViewModel(global, isAdmin);
        if (form is not null)
        {
            model.Form = form.WithDisplay(global, isAdmin);
        }

        return model;
    }
}
