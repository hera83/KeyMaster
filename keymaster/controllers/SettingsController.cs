using keymaster.Extensions;
using keymaster.Infrastructure.Authentication;
using keymaster.Managers.Settings.Dtos;
using keymaster.Managers.Settings.Interfaces;
using keymaster.ViewModels.Settings;
using keymaster.ViewModels.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace keymaster.Controllers;

/// <summary>
/// Administration → Generelt: systemindstillingerne (instans, tidszone, adresse, tema, dashboard, påmindelser, synkronisering,
/// standardintervaller og opbevaringstider). Kun administratorer, og gem kræver genbekræftelse. Ændringer gælder uden genstart.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public class SettingsController(ISettingsManager settingsManager) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var settings = await settingsManager.GetAsync(SettingsPage.General, cancellationToken);
        return View(settings.ToIndexSettingsViewModel());
    }

    [HttpPost]
    [RequireRecentAuthentication]
    public async Task<IActionResult> Index(IndexSettingsViewModel model, CancellationToken cancellationToken)
    {
        var result = await settingsManager.SaveAsync(SettingsPage.General, model.Fields.ToSettingValues(), model.Stamp,
            UserPrincipalFactory.GetUserId(User), cancellationToken);
        switch (result.Result)
        {
            case SaveSettingsResult.Saved:
                TempData.SetSuccess("Indstillingerne er gemt og gælder med det samme.");
                return RedirectToAction(nameof(Index));
            case SaveSettingsResult.Unchanged:
                TempData.SetSuccess("Ingen indstillinger blev ændret.");
                return RedirectToAction(nameof(Index));
            case SaveSettingsResult.Conflict:
                ModelState.AddModelError(string.Empty, "Indstillingerne er ændret af en anden, siden du åbnede siden. Indlæs siden igen, og gentag ændringen.");
                break;
            default:
                SettingsErrors.Add(ModelState, model.Fields, result.Errors);
                break;
        }

        var settings = await settingsManager.GetAsync(SettingsPage.General, cancellationToken);
        return View(model.WithDisplay(settings));
    }
}
