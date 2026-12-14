using keymaster.Extensions;
using keymaster.Infrastructure.Authentication;
using keymaster.Managers.Mail.Dtos;
using keymaster.Managers.Mail.Interfaces;
using keymaster.ViewModels.EmailTemplates;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace keymaster.Controllers;

/// <summary>
/// E-mailskabelonerne (fanen Skabeloner under Notifikationer). Administrator og Drift kan se dem, og kun en administrator med
/// genbekræftelse kan rette dem. Knappen Forhåndsvis viser resultatet med eksempeldata uden at gemme.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.Operations)]
public class EmailTemplatesController(IMailManager mailManager, IAuthorizationService authorizationService) : Controller
{
    public const string PreviewCommand = "preview";

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var templates = await mailManager.GetTemplatesAsync(cancellationToken);
        var isAdmin = (await authorizationService.AuthorizeAsync(User, AuthorizationPolicies.AdminOnly)).Succeeded;
        return View(templates.ToIndexEmailTemplatesViewModel(isAdmin));
    }

    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [RequireRecentAuthentication]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var template = await mailManager.GetTemplateAsync(id, cancellationToken);
        if (template is null)
        {
            return NotFound();
        }

        var model = template.ToEditEmailTemplatesViewModel();
        return View(model.WithDisplay(template, mailManager.Preview(template.Type, template.Subject, template.Body).Preview));
    }

    /// <summary>Gemmer, eller viser forhåndsvisningen uden at gemme, når command er preview.</summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [RequireRecentAuthentication]
    public async Task<IActionResult> Edit(Guid id, EditEmailTemplatesViewModel model, string? command, CancellationToken cancellationToken)
    {
        var template = await mailManager.GetTemplateAsync(id, cancellationToken);
        if (template is null)
        {
            return NotFound();
        }

        var (preview, errors) = mailManager.Preview(template.Type, model.Subject, model.Body);
        foreach (var (field, message) in errors.Where(x => !ModelState.TryGetValue(x.Field, out var entry) || entry.Errors.Count == 0))
        {
            ModelState.AddModelError(field, message);
        }

        if (command == PreviewCommand || !ModelState.IsValid)
        {
            // Forhåndsvisningen er en visning og ikke en ændring, så den svarer uden Post/Redirect/Get.
            return View(model.WithDisplay(template, preview));
        }

        var result = await mailManager.UpdateTemplateAsync(id, model.ToUpdateEmailTemplateDto(), model.ConcurrencyStamp, cancellationToken);
        switch (result.Result)
        {
            case MailActionResult.Success:
                TempData.SetSuccess($"Skabelonen {template.Type.GetDisplayName()} er gemt. Nye mails bruger den nye version.");
                return RedirectToAction(nameof(Index));
            case MailActionResult.NotFound:
                return NotFound();
            case MailActionResult.Invalid:
                ModelState.AddModelError(result.Field ?? string.Empty, result.Message ?? "Ugyldig værdi.");
                break;
            default:
                ModelState.AddModelError(string.Empty, "Skabelonen er ændret af en anden, siden du åbnede den. Indlæs siden igen, og gentag ændringen.");
                break;
        }

        return View(model.WithDisplay(template, preview));
    }
}
