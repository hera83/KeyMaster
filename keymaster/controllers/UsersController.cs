using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Audit;
using keymaster.Infrastructure.Authentication;
using keymaster.Infrastructure.TagHelpers;
using keymaster.Managers.Services.Interfaces;
using keymaster.Managers.TwoFactor.Interfaces;
using keymaster.Repositories.Users.Interfaces;
using keymaster.ViewModels.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace keymaster.Controllers;

/// <summary>
/// Brugeradministration. Oprettelse, rettelse (roller), ny adgangskode, sletning og nulstilling af totrinsbekræftelse
/// kræver et login eller en genbekræftelse inden for de sidste 15 minutter.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public class UsersController(
    IUserRepository userRepository,
    ITwoFactorManager twoFactorManager,
    IServiceManager serviceManager,
    MfaSettings mfaSettings,
    IAuditTrail auditTrail) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var users = await userRepository.GetAllAsync(cancellationToken);
        return View(users.ToIndexUsersViewModel(UserPrincipalFactory.GetUserId(User), mfaSettings.IsRequiredFor));
    }

    [HttpGet]
    [RequireRecentAuthentication]
    public IActionResult Create() => View(new CreateUsersViewModel());

    [HttpPost]
    [RequireRecentAuthentication]
    public async Task<IActionResult> Create(CreateUsersViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            model.Password = string.Empty;
            return View(model);
        }

        var user = await userRepository.CreateAsync(model.ToCreateUserDto(), cancellationToken);
        if (user is null)
        {
            ModelState.AddModelError(nameof(model.UserName), "Brugernavnet findes allerede.");
            model.Password = string.Empty;
            return View(model);
        }

        await auditTrail.RecordAsync(user.ToCreatedAuditRecord(), cancellationToken);
        TempData.SetSuccess($"Brugeren {user.UserName} er oprettet.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [RequireRecentAuthentication]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        return View(user.ToEditUsersViewModel(UserPrincipalFactory.GetUserId(User)));
    }

    [HttpPost]
    [RequireRecentAuthentication]
    public async Task<IActionResult> Edit(Guid id, EditUsersViewModel model, CancellationToken cancellationToken)
    {
        var existing = await userRepository.GetByIdAsync(id, cancellationToken);
        if (existing is null)
        {
            return NotFound();
        }

        // Ingen kan ændre sin egen rolle eller deaktivere sig selv. Så findes der altid mindst én aktiv administrator.
        model.IsCurrentUser = id == UserPrincipalFactory.GetUserId(User);
        if (model.IsCurrentUser && (model.Role != existing.Role || !model.IsActive))
        {
            ModelState.AddModelError(string.Empty, "Du kan ikke ændre din egen rolle eller deaktivere dig selv.");
        }

        if (!ModelState.IsValid)
        {
            model.FillDisplayFields(existing);
            return View(model);
        }

        var updated = await userRepository.UpdateAsync(id, model.ToUpdateUserDto(), cancellationToken);
        if (updated is null)
        {
            return NotFound();
        }

        var record = existing.ToUpdatedAuditRecord(updated);
        if (record.Changes is not null)
        {
            await auditTrail.RecordAsync(record, cancellationToken);
        }

        TempData.SetSuccess($"Brugeren {updated.UserName} er gemt.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [RequireRecentAuthentication]
    public async Task<IActionResult> ResetPassword(Guid id, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        return View(user.ToResetPasswordUsersViewModel());
    }

    [HttpPost]
    [RequireRecentAuthentication]
    public async Task<IActionResult> ResetPassword(Guid id, ResetPasswordUsersViewModel model, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            model.UserName = user.UserName;
            model.NewPassword = string.Empty;
            model.ConfirmPassword = string.Empty;
            return View(model);
        }

        if (!await userRepository.SetPasswordAsync(id, model.NewPassword, cancellationToken))
        {
            return NotFound();
        }

        await auditTrail.RecordAsync(user.ToPasswordResetAuditRecord(), cancellationToken);
        TempData.SetSuccess($"Brugeren {user.UserName} har fået en ny adgangskode og er logget ud alle steder.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Sletter en bruger. Bekræftelsesdialogen (km-confirm) sender brugernavnet som ConfirmValue, og det kontrolleres her.</summary>
    [HttpPost]
    [RequireRecentAuthentication(ReturnAction = nameof(Index))]
    public async Task<IActionResult> Delete(
        Guid id,
        [FromForm(Name = ConfirmTagHelper.ConfirmValueField)] string? confirmValue,
        CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        if (id == UserPrincipalFactory.GetUserId(User))
        {
            await auditTrail.RecordAsync(user.ToDeletedAuditRecord(AuditResult.Denied, "Forsøg på at slette sig selv."), cancellationToken);
            return BadRequest();
        }

        if (!string.Equals(confirmValue?.Trim(), user.UserName, StringComparison.OrdinalIgnoreCase))
        {
            await auditTrail.RecordAsync(user.ToDeletedAuditRecord(AuditResult.Failure, "Brugernavnet blev ikke bekræftet."), cancellationToken);
            TempData.SetError($"Brugeren {user.UserName} blev ikke slettet, fordi brugernavnet ikke blev skrevet korrekt.");
            return RedirectToAction(nameof(Index));
        }

        // Via manageren, så brugerens hemmeligheder i secret store (TOTP) slettes med.
        if (!await twoFactorManager.DeleteUserAsync(id, cancellationToken))
        {
            return NotFound();
        }

        await auditTrail.RecordAsync(user.ToDeletedAuditRecord(AuditResult.Success), cancellationToken);
        TempData.SetSuccess($"Brugeren {user.UserName} er slettet.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Nulstiller en brugers totrinsbekræftelse, fx når telefonen er væk. Brugeren bliver logget ud og skal tilmelde sig igen.
    /// Bekræftelsesdialogen (km-confirm) kræver en begrundelse, som gemmes i revisionsloggen.
    /// </summary>
    [HttpPost]
    [RequireRecentAuthentication(ReturnAction = nameof(Edit), KeepId = true)]
    public async Task<IActionResult> ResetTwoFactor(
        Guid id,
        [FromForm(Name = ConfirmTagHelper.ReasonField)] string? reason,
        CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        // Ens egen totrinsbekræftelse slås fra på siden Totrinsbekræftelse, så det kræver koden.
        if (id == UserPrincipalFactory.GetUserId(User))
        {
            await auditTrail.RecordAsync(user.ToMfaResetAuditRecord(AuditResult.Denied, "Forsøg på at nulstille sin egen totrinsbekræftelse."), cancellationToken);
            return BadRequest();
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            TempData.SetError("Totrinsbekræftelsen blev ikke nulstillet, fordi begrundelsen manglede.");
            return RedirectToAction(nameof(Edit), new { id });
        }

        if (!user.TwoFactorEnabled)
        {
            TempData.SetError($"Brugeren {user.UserName} har ikke slået totrinsbekræftelse til.");
            return RedirectToAction(nameof(Edit), new { id });
        }

        if (await twoFactorManager.DisableAsync(id, cancellationToken) is null)
        {
            return NotFound();
        }

        await auditTrail.RecordAsync(user.ToMfaResetAuditRecord(AuditResult.Success, reason.Trim()), cancellationToken);
        TempData.SetSuccess(mfaSettings.IsRequiredFor(user.Role)
            ? $"Totrinsbekræftelsen for {user.UserName} er nulstillet. Brugeren er logget ud og skal tilmelde sig igen ved næste login."
            : $"Totrinsbekræftelsen for {user.UserName} er nulstillet. Brugeren er logget ud og kan slå den til igen under Totrinsbekræftelse.");
        return RedirectToAction(nameof(Edit), new { id });
    }

    /// <summary>Adgang til services: de miljøer og services, brugeren kan se. Administratorer har altid adgang til alle.</summary>
    [HttpGet]
    [RequireRecentAuthentication]
    public async Task<IActionResult> Access(Guid id, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        var access = await serviceManager.GetUserAccessAsync(id, cancellationToken);
        var services = await serviceManager.GetSummariesAsync(cancellationToken);
        return View(user.ToAccessUsersViewModel(access, services));
    }

    [HttpPost]
    [RequireRecentAuthentication]
    public async Task<IActionResult> Access(Guid id, AccessUsersViewModel model, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        if (user.Role == UserRole.Administrator)
        {
            TempData.SetError($"{user.UserName} er administrator og har altid adgang til alle services.");
            return RedirectToAction(nameof(Edit), new { id });
        }

        var before = await serviceManager.GetUserAccessAsync(id, cancellationToken);
        var services = await serviceManager.GetSummariesAsync(cancellationToken);
        if (!await serviceManager.SetUserAccessAsync(id, model.ToUserServiceAccessDto(), cancellationToken))
        {
            return NotFound();
        }

        var after = await serviceManager.GetUserAccessAsync(id, cancellationToken);
        var record = user.ToServiceAccessChangedAuditRecord(before, after, services);
        if (record.Changes is not null)
        {
            await auditTrail.RecordAsync(record, cancellationToken);
        }

        TempData.SetSuccess($"Adgangen til services for {user.UserName} er gemt.");
        return RedirectToAction(nameof(Edit), new { id });
    }
}
