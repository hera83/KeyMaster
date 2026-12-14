using keymaster.Extensions;
using keymaster.Infrastructure.Authentication;
using keymaster.Infrastructure.TagHelpers;
using keymaster.Repositories.Users.Interfaces;
using keymaster.ViewModels.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace keymaster.Controllers;

[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public class UsersController(IUserRepository userRepository) : Controller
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
            return View(model);
        }

        var user = await userRepository.CreateAsync(model.ToCreateUserDto(), cancellationToken);
        if (user is null)
        {
            ModelState.AddModelError(nameof(model.UserName), "Brugernavnet findes allerede.");
            model.Password = string.Empty;
            return View(model);
        }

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

        return View(user.ToEditUsersViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, EditUsersViewModel model, CancellationToken cancellationToken)
    {
        // En administrator kan ikke deaktivere sig selv eller fjerne sin egen admin-rettighed (cookieauth.md regel 7).
        if (id == UserPrincipalFactory.GetUserId(User) && (!model.IsAdmin || !model.IsActive))
        {
            ModelState.AddModelError(string.Empty, "Du kan ikke deaktivere dig selv eller fjerne din egen administrator-rettighed.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var updated = await userRepository.UpdateAsync(id, model.ToUpdateUserDto(), cancellationToken);
        if (updated is null)
        {
            return NotFound();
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
        if (!ModelState.IsValid)
        {
            model.NewPassword = string.Empty;
            model.ConfirmPassword = string.Empty;
            return View(model);
        }

        if (!await userRepository.SetPasswordAsync(id, model.NewPassword, cancellationToken))
        {
            return NotFound();
        }

        TempData.SetSuccess($"Brugeren {model.UserName} har fået en ny adgangskode og er logget ud alle steder.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Sletter en bruger. Bekræftelsesdialogen (km-confirm) sender brugernavnet som ConfirmValue, og det kontrolleres her.</summary>
    [HttpPost]
    public async Task<IActionResult> Delete(
        Guid id,
        [FromForm(Name = ConfirmTagHelper.ConfirmValueField)] string? confirmValue,
        CancellationToken cancellationToken)
    {
        if (id == UserPrincipalFactory.GetUserId(User))
        {
            return BadRequest();
        }

        var user = await userRepository.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        if (!string.Equals(confirmValue?.Trim(), user.UserName, StringComparison.OrdinalIgnoreCase))
        {
            TempData.SetError($"Brugeren {user.UserName} blev ikke slettet, fordi brugernavnet ikke blev skrevet korrekt.");
            return RedirectToAction(nameof(Index));
        }

        if (!await userRepository.DeleteAsync(id, cancellationToken))
        {
            return NotFound();
        }

        TempData.SetSuccess($"Brugeren {user.UserName} er slettet.");
        return RedirectToAction(nameof(Index));
    }
}
