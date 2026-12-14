using keymaster.Extensions;
using keymaster.Infrastructure.Authentication;
using keymaster.Managers.Mail.Dtos;
using keymaster.Managers.Mail.Interfaces;
using keymaster.Services.Smtp.Dtos.Send;
using keymaster.ViewModels.SmtpSettings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace keymaster.Controllers;

/// <summary>
/// Administration → E-mail (SMTP): forbindelsen til SMTP-serveren og testmail. Kun administratorer. Indstillingerne kræver
/// genbekræftelse, og adgangskoden gemmes kun i secret store og vises aldrig igen.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public class SmtpSettingsController(IMailManager mailManager) : Controller
{
    [HttpGet]
    [RequireRecentAuthentication]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var settings = await mailManager.GetSettingsAsync(cancellationToken);
        return View(settings.ToIndexSmtpSettingsViewModel());
    }

    [HttpPost]
    [RequireRecentAuthentication]
    public async Task<IActionResult> Index(IndexSmtpSettingsViewModel model, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var result = await mailManager.SaveSettingsAsync(model.ToSaveSmtpSettingsDto(), model.ConcurrencyStamp, cancellationToken);
            switch (result.Result)
            {
                case MailActionResult.Success:
                    TempData.SetSuccess("SMTP-indstillingerne er gemt. Send en testmail for at kontrollere forbindelsen.");
                    return RedirectToAction(nameof(Index));
                case MailActionResult.Invalid:
                    ModelState.AddModelError(result.Field ?? string.Empty, result.Message ?? "Ugyldig værdi.");
                    break;
                default:
                    ModelState.AddModelError(string.Empty, "Indstillingerne er ændret af en anden, siden du åbnede siden. Indlæs siden igen, og gentag ændringen.");
                    break;
            }
        }

        // Adgangskoden sendes aldrig tilbage til browseren, heller ikke når formularen vises igen. Feltets fejl beholdes.
        var passwordErrors = ModelState[nameof(IndexSmtpSettingsViewModel.NewPassword)]?.Errors.Select(x => x.ErrorMessage).ToList() ?? [];
        ModelState.Remove(nameof(IndexSmtpSettingsViewModel.NewPassword));
        foreach (var error in passwordErrors)
        {
            ModelState.AddModelError(nameof(IndexSmtpSettingsViewModel.NewPassword), error);
        }
        var settings = await mailManager.GetSettingsAsync(cancellationToken);
        return View(model.WithDisplay(settings));
    }

    [HttpGet]
    public async Task<IActionResult> TestMail(string? recipient, CancellationToken cancellationToken)
    {
        var settings = await mailManager.GetSettingsAsync(cancellationToken);
        return View(settings.ToTestMailSmtpSettingsViewModel(recipient));
    }

    /// <summary>Sender en testmail med det samme (ét forsøg) og viser mailens detaljer med resultatet.</summary>
    [HttpPost]
    public async Task<IActionResult> TestMail(TestMailSmtpSettingsViewModel model, CancellationToken cancellationToken)
    {
        var settings = await mailManager.GetSettingsAsync(cancellationToken);
        if (!ModelState.IsValid)
        {
            return View(settings.ToTestMailSmtpSettingsViewModel(model.Recipient));
        }

        var result = await mailManager.SendTestAsync(model.Recipient, User.Identity?.Name ?? "Ukendt", cancellationToken);
        switch (result.Result)
        {
            case MailActionResult.Invalid:
                ModelState.AddModelError(nameof(model.Recipient), result.Message);
                return View(settings.ToTestMailSmtpSettingsViewModel(model.Recipient));
            case MailActionResult.NotConfigured:
                TempData.SetError("SMTP er ikke sat op. Udfyld SMTP-server og afsender, og gem, før du sender en testmail.");
                return RedirectToAction(nameof(Index));
        }

        if (result.Outcome == SmtpSendOutcome.Sent)
        {
            TempData.SetSuccess("Testmailen er sendt. SMTP-serveren tog imod den. Tjek, at den er kommet frem.");
        }
        else
        {
            TempData.SetError($"Testmailen blev ikke sendt: {result.Message}");
        }

        return RedirectToAction(nameof(NotificationsController.Details), "Notifications", new { id = result.JobId });
    }
}
