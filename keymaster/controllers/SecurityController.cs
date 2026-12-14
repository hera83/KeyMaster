using keymaster.Extensions;
using keymaster.Infrastructure.Authentication;
using keymaster.Infrastructure.Settings;
using keymaster.Managers.Settings.Dtos;
using keymaster.Managers.Settings.Interfaces;
using keymaster.ViewModels.Security;
using keymaster.ViewModels.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace keymaster.Controllers;

/// <summary>
/// Administration → Sikkerhed: krav om totrin, genbekræftelse, sessionens længde og tilladte destinationer for offentlige
/// adresser, systemets sikkerhedstilstand og genkryptering af secret store efter et nøgleskift. Kun administratorer med genbekræftelse.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public class SecurityController(ISettingsManager settingsManager, SystemSettingsProvider settingsProvider) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var settings = await settingsManager.GetAsync(SettingsPage.Security, cancellationToken);
        var status = await settingsManager.GetSecurityStatusAsync(cancellationToken);
        return View(settings.ToIndexSecurityViewModel(status, settingsProvider.Current));
    }

    [HttpPost]
    [RequireRecentAuthentication]
    public async Task<IActionResult> Index(IndexSecurityViewModel model, CancellationToken cancellationToken)
    {
        var result = await settingsManager.SaveAsync(SettingsPage.Security, model.Fields.ToSettingValues(), model.Stamp,
            UserPrincipalFactory.GetUserId(User), cancellationToken);
        switch (result.Result)
        {
            case SaveSettingsResult.Saved:
                TempData.SetSuccess("Sikkerhedsindstillingerne er gemt og gælder med det samme.");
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

        var settings = await settingsManager.GetAsync(SettingsPage.Security, cancellationToken);
        var status = await settingsManager.GetSecurityStatusAsync(cancellationToken);
        return View(model.WithDisplay(settings, status, settingsProvider.Current));
    }

    /// <summary>Genkrypterer hemmeligheder med en tidligere nøgle med den aktuelle (nøglerotation).</summary>
    [HttpPost]
    [RequireRecentAuthentication(ReturnAction = nameof(Index))]
    public async Task<IActionResult> Reencrypt(CancellationToken cancellationToken)
    {
        var result = await settingsManager.ReencryptSecretsAsync(cancellationToken);
        if (result.UnknownKey > 0)
        {
            TempData.SetError($"Genkrypteret: {Secrets(result.Reencrypted)}. {Secrets(result.UnknownKey)} er krypteret med en nøgle, der ikke er indlæst. " +
                              "Tilføj nøglen i SecretStore:PreviousEncryptionKeys, genstart, og prøv igen.");
        }
        else if (result.Remaining > 0)
        {
            TempData.SetSuccess($"Genkrypteret: {Secrets(result.Reencrypted)}. Mangler stadig: {Secrets(result.Remaining)}. Klik Genkryptér igen.");
        }
        else
        {
            TempData.SetSuccess(result.Reencrypted == 0
                ? "Alle hemmeligheder er allerede krypteret med den aktuelle nøgle."
                : $"Genkrypteret med den aktuelle nøgle: {Secrets(result.Reencrypted)}. Den tidligere nøgle kan fjernes fra SecretStore:PreviousEncryptionKeys.");
        }

        return RedirectToAction(nameof(Index));
    }

    private static string Secrets(int count) => count == 1 ? "1 hemmelighed" : $"{count} hemmeligheder";
}
