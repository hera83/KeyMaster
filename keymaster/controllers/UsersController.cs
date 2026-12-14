using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Audit;
using keymaster.Infrastructure.Authentication;
using keymaster.Infrastructure.TagHelpers;
using keymaster.Repositories.Users.Interfaces;
using keymaster.ViewModels.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace keymaster.Controllers;

[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public class UsersController(IUserRepository userRepository, IAuditTrail auditTrail) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var users = await userRepository.GetAllAsync(cancellationToken);
        return View(users.ToIndexUsersViewModel(UserPrincipalFactory.GetUserId(User)));
    }

    [HttpGet]
    public IActionResult Create() => View(new CreateUsersViewModel());

    [HttpPost]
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
            model.UserName = existing.UserName;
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

        if (!await userRepository.DeleteAsync(id, cancellationToken))
        {
            return NotFound();
        }

        await auditTrail.RecordAsync(user.ToDeletedAuditRecord(AuditResult.Success), cancellationToken);
        TempData.SetSuccess($"Brugeren {user.UserName} er slettet.");
        return RedirectToAction(nameof(Index));
    }
}
