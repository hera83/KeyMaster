using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Audit;
using keymaster.Infrastructure.Authentication;
using keymaster.Infrastructure.Security;
using keymaster.Repositories.Users.Interfaces;
using keymaster.ViewModels.Account;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace keymaster.Controllers;

public class AccountController(IUserRepository userRepository, LoginThrottle loginThrottle, IAuditTrail auditTrail) : Controller
{
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null) => View(new LoginAccountViewModel { ReturnUrl = returnUrl });

    /// <summary>
    /// Login. Begrænset pr. IP-adresse (rate limiteren, policy "login") og pr. brugernavn (LoginThrottle):
    /// for mange forsøg giver 429 og statussiden, også med den rigtige adgangskode.
    /// </summary>
    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(LoginRateLimitSettings.PolicyName)]
    public async Task<IActionResult> Login(LoginAccountViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (loginThrottle.IsBlocked(model.UserName))
        {
            await auditTrail.RecordAsync(
                AccountViewModelMapper.ToLoginFailedAuditRecord(model.UserName, AuditResult.Denied, "For mange mislykkede forsøg på brugernavnet."),
                cancellationToken);
            return StatusCode(StatusCodes.Status429TooManyRequests);
        }

        var user = await userRepository.ValidateCredentialsAsync(model.UserName, model.Password, cancellationToken);
        if (user is null)
        {
            loginThrottle.RegisterFailure(model.UserName);
            await auditTrail.RecordAsync(
                AccountViewModelMapper.ToLoginFailedAuditRecord(model.UserName, AuditResult.Failure, "Forkert brugernavn eller adgangskode, eller brugeren er deaktiveret."),
                cancellationToken);
            ModelState.AddModelError(string.Empty, "Forkert brugernavn eller adgangskode.");
            return View(model);
        }

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, UserPrincipalFactory.Create(user),
            new AuthenticationProperties { IsPersistent = model.RememberMe });
        await auditTrail.RecordAsync(user.ToLoginAuditRecord(), cancellationToken);

        return Url.IsLocalUrl(model.ReturnUrl) ? LocalRedirect(model.ReturnUrl) : RedirectToAction(nameof(HomeController.Index), "Home");
    }

    [HttpPost]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await auditTrail.RecordAsync(AccountViewModelMapper.ToLogoutAuditRecord(), cancellationToken);
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied() => View();

    [HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordAccountViewModel());

    [HttpPost]
    public async Task<IActionResult> ChangePassword(ChangePasswordAccountViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Gæt på den nuværende adgangskode tæller med i samme grænse som login.
        var userName = User.Identity?.Name ?? string.Empty;
        if (loginThrottle.IsBlocked(userName))
        {
            await auditTrail.RecordAsync(
                AccountViewModelMapper.ToPasswordChangedAuditRecord(AuditResult.Denied, "For mange mislykkede forsøg på brugernavnet."),
                cancellationToken);
            return StatusCode(StatusCodes.Status429TooManyRequests);
        }

        var userId = UserPrincipalFactory.GetUserId(User);
        var user = userId is null ? null : await userRepository.ChangePasswordAsync(userId.Value, model.CurrentPassword, model.NewPassword, cancellationToken);
        if (user is null)
        {
            loginThrottle.RegisterFailure(userName);
            await auditTrail.RecordAsync(
                AccountViewModelMapper.ToPasswordChangedAuditRecord(AuditResult.Failure, "Den nuværende adgangskode var forkert."),
                cancellationToken);
            ModelState.AddModelError(nameof(model.CurrentPassword), "Den nuværende adgangskode er forkert.");
            return View(model);
        }

        // Ny security stamp: log ind igen, så cookien stadig er gyldig.
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, UserPrincipalFactory.Create(user));
        await auditTrail.RecordAsync(AccountViewModelMapper.ToPasswordChangedAuditRecord(AuditResult.Success), cancellationToken);
        TempData.SetSuccess("Din adgangskode er ændret.");
        return RedirectToAction(nameof(HomeController.Index), "Home");
    }
}
