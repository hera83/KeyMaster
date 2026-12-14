using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Audit;
using keymaster.Infrastructure.Authentication;
using keymaster.Infrastructure.Security;
using keymaster.Managers.TwoFactor.Dtos;
using keymaster.Managers.TwoFactor.Interfaces;
using keymaster.Repositories.Users.Dtos;
using keymaster.Repositories.Users.Interfaces;
using keymaster.ViewModels.Account;
using keymaster.ViewModels.Shared;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace keymaster.Controllers;

/// <summary>
/// Login (adgangskode og evt. kode), tvungen tilmelding til totrinsbekræftelse, genbekræftelse, log ud og skift af adgangskode.
/// Mellemtrinnet mellem adgangskode og kode holdes i cookien fra <see cref="TwoFactorAuthentication"/>.
/// </summary>
public class AccountController(
    IUserRepository userRepository,
    ITwoFactorManager twoFactorManager,
    LoginThrottle loginThrottle,
    MfaSettings mfaSettings,
    TimeProvider timeProvider,
    IAuditTrail auditTrail) : Controller
{
    private const string StepExpired = "Login-trinnet er udløbet. Log ind igen.";
    private const string WrongCode = "Koden er forkert eller allerede brugt. Vent på den næste kode i appen, og prøv igen.";

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null) => View(new LoginAccountViewModel { ReturnUrl = returnUrl });

    /// <summary>
    /// Login. Begrænset pr. IP-adresse (rate limiteren, policy "login") og pr. brugernavn (LoginThrottle):
    /// for mange forsøg giver 429 og statussiden, også med den rigtige adgangskode.
    /// Har brugeren totrinsbekræftelse, eller kræver rollen det, fortsætter login på LoginTwoFactor eller LoginSetupTwoFactor.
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

        if (user.TwoFactorEnabled || mfaSettings.IsRequiredFor(user.Role))
        {
            // Adgangskoden er rigtig, men login er ikke færdigt: koden eller tilmeldingen mangler.
            var step = user.TwoFactorEnabled ? TwoFactorAuthentication.VerifyStep : TwoFactorAuthentication.EnrollStep;
            await TwoFactorAuthentication.SignInAsync(HttpContext, user, step, model.RememberMe);
            return RedirectToAction(user.TwoFactorEnabled ? nameof(LoginTwoFactor) : nameof(LoginSetupTwoFactor), new { returnUrl = model.ReturnUrl });
        }

        var now = timeProvider.GetUtcNow();
        await userRepository.RecordLoginAsync(user.Id, now.UtcDateTime, cancellationToken);
        await UserSignIn.SignInAsync(HttpContext, user, UserClaimTypes.PasswordMethod, now, model.RememberMe);
        await auditTrail.RecordAsync(user.ToLoginAuditRecord(), cancellationToken);
        return RedirectToLocal(model.ReturnUrl);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> LoginTwoFactor(string? returnUrl = null)
    {
        if (await TwoFactorAuthentication.ReadAsync(HttpContext, TwoFactorAuthentication.VerifyStep) is null)
        {
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        return View(new LoginTwoFactorAccountViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(LoginRateLimitSettings.PolicyName)]
    public async Task<IActionResult> LoginTwoFactor(LoginTwoFactorAccountViewModel model, CancellationToken cancellationToken)
    {
        var state = await TwoFactorAuthentication.ReadAsync(HttpContext, TwoFactorAuthentication.VerifyStep);
        if (state is null)
        {
            return await RestartLoginAsync(model.ReturnUrl);
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (await IsBlockedAsync(state.UserName, cancellationToken))
        {
            return StatusCode(StatusCodes.Status429TooManyRequests);
        }

        var outcome = await twoFactorManager.VerifyLoginCodeAsync(state.UserId, state.SecurityStamp, model.Code, cancellationToken);
        if (outcome.Result == TwoFactorResult.NotAvailable)
        {
            return await RestartLoginAsync(model.ReturnUrl);
        }

        if (outcome.Result != TwoFactorResult.Success)
        {
            await RegisterCodeFailureAsync(state.UserName, outcome.Result, cancellationToken);
            ModelState.AddModelError(nameof(model.Code), WrongCode);
            model.Code = string.Empty;
            return View(model);
        }

        return await CompleteLoginAsync(outcome.User!, state.RememberMe, model.ReturnUrl, AccountViewModelMapper.LoginWithCode, cancellationToken);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> LoginRecoveryCode(string? returnUrl = null)
    {
        if (await TwoFactorAuthentication.ReadAsync(HttpContext, TwoFactorAuthentication.VerifyStep) is null)
        {
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        return View(new LoginRecoveryCodeAccountViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(LoginRateLimitSettings.PolicyName)]
    public async Task<IActionResult> LoginRecoveryCode(LoginRecoveryCodeAccountViewModel model, CancellationToken cancellationToken)
    {
        var state = await TwoFactorAuthentication.ReadAsync(HttpContext, TwoFactorAuthentication.VerifyStep);
        if (state is null)
        {
            return await RestartLoginAsync(model.ReturnUrl);
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (await IsBlockedAsync(state.UserName, cancellationToken))
        {
            return StatusCode(StatusCodes.Status429TooManyRequests);
        }

        var outcome = await twoFactorManager.RedeemRecoveryCodeAsync(state.UserId, state.SecurityStamp, model.RecoveryCode, cancellationToken);
        if (outcome.Result == TwoFactorResult.NotAvailable)
        {
            return await RestartLoginAsync(model.ReturnUrl);
        }

        if (outcome.Result != TwoFactorResult.Success)
        {
            await RegisterCodeFailureAsync(state.UserName, outcome.Result, cancellationToken);
            ModelState.AddModelError(nameof(model.RecoveryCode), "Gendannelseskoden er forkert eller allerede brugt.");
            model.RecoveryCode = string.Empty;
            return View(model);
        }

        var user = outcome.User!;
        await auditTrail.RecordAsync(user.ToRecoveryCodeUsedAuditRecord(outcome.RemainingRecoveryCodes), cancellationToken);
        TempData.SetSuccess(outcome.RemainingRecoveryCodes <= 3
            ? $"Du er logget ind med en gendannelseskode og har {outcome.RemainingRecoveryCodes} tilbage. Lav nye under Totrinsbekræftelse i profilmenuen."
            : $"Du er logget ind med en gendannelseskode og har {outcome.RemainingRecoveryCodes} tilbage.");
        return await CompleteLoginAsync(user, state.RememberMe, model.ReturnUrl, AccountViewModelMapper.LoginWithRecoveryCode, cancellationToken);
    }

    /// <summary>Tvungen tilmelding: rollen kræver totrinsbekræftelse, og brugeren har ikke slået den til endnu.</summary>
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> LoginSetupTwoFactor(string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        var state = await TwoFactorAuthentication.ReadAsync(HttpContext, TwoFactorAuthentication.EnrollStep);
        var enrollment = state is null ? null : await StartLoginEnrollmentAsync(state, cancellationToken);
        if (enrollment is null)
        {
            return await RestartLoginAsync(returnUrl);
        }

        return View(new LoginSetupTwoFactorAccountViewModel { ReturnUrl = returnUrl, Setup = enrollment.ToTotpSetupViewModel() });
    }

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(LoginRateLimitSettings.PolicyName)]
    public async Task<IActionResult> LoginSetupTwoFactor(LoginSetupTwoFactorAccountViewModel model, CancellationToken cancellationToken)
    {
        var state = await TwoFactorAuthentication.ReadAsync(HttpContext, TwoFactorAuthentication.EnrollStep);
        var enrollment = state is null ? null : await StartLoginEnrollmentAsync(state, cancellationToken);
        if (state is null || enrollment is null)
        {
            return await RestartLoginAsync(model.ReturnUrl);
        }

        model.Setup = enrollment.ToTotpSetupViewModel();
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (await IsBlockedAsync(state.UserName, cancellationToken))
        {
            return StatusCode(StatusCodes.Status429TooManyRequests);
        }

        var outcome = await twoFactorManager.ConfirmEnrollmentAsync(state.UserId, model.Code, state.SecurityStamp, cancellationToken);
        if (outcome.Result is TwoFactorResult.NotAvailable or TwoFactorResult.NotEnrolling)
        {
            return await RestartLoginAsync(model.ReturnUrl);
        }

        if (outcome.Result != TwoFactorResult.Success)
        {
            await RegisterCodeFailureAsync(state.UserName, outcome.Result, cancellationToken);
            ModelState.AddModelError(nameof(model.Code), "Koden passer ikke. Tjek, at uret på din telefon går rigtigt, og skriv den nyeste kode fra appen.");
            model.Code = string.Empty;
            return View(model);
        }

        var user = outcome.User!;
        await auditTrail.RecordAsync(user.ToMfaEnabledAuditRecord(), cancellationToken);
        await TwoFactorAuthentication.SignOutAsync(HttpContext);
        await UserSignIn.SignInAsync(HttpContext, user, UserClaimTypes.MfaMethod, timeProvider.GetUtcNow(), state.RememberMe);
        await auditTrail.RecordAsync(user.ToLoginAuditRecord("Efter tilmelding til totrinsbekræftelse."), cancellationToken);

        // Koderne vises direkte i svaret (ingen Post/Redirect/Get), så de aldrig ligger i TempData eller en cookie.
        var continueUrl = Url.IsLocalUrl(model.ReturnUrl) ? model.ReturnUrl : Url.Action(nameof(HomeController.Index), "Home") ?? "/";
        return View("LoginRecoveryCodes", outcome.RecoveryCodes.ToRecoveryCodesViewModel(continueUrl, "Fortsæt til KeyMaster"));
    }

    /// <summary>Bekræft din identitet: kritiske handlinger kræver et login eller en genbekræftelse inden for de sidste 15 minutter.</summary>
    [HttpGet]
    public async Task<IActionResult> Reauthenticate(string? returnUrl = null, bool repeat = false, CancellationToken cancellationToken = default)
    {
        var status = await twoFactorManager.GetStatusAsync(CurrentUserId, cancellationToken);
        return View(new ReauthenticateAccountViewModel
        {
            ReturnUrl = returnUrl,
            Repeat = repeat,
            CodeRequired = status?.Enabled == true,
            Minutes = mfaSettings.ReauthenticationMinutes
        });
    }

    [HttpPost]
    [EnableRateLimiting(LoginRateLimitSettings.PolicyName)]
    public async Task<IActionResult> Reauthenticate(ReauthenticateAccountViewModel model, CancellationToken cancellationToken)
    {
        var status = await twoFactorManager.GetStatusAsync(CurrentUserId, cancellationToken);
        model.CodeRequired = status?.Enabled == true;
        model.Minutes = mfaSettings.ReauthenticationMinutes;
        if (model.CodeRequired && string.IsNullOrWhiteSpace(model.Code))
        {
            ModelState.AddModelError(nameof(model.Code), "Skriv koden fra din authenticator-app eller en gendannelseskode.");
        }

        if (!ModelState.IsValid)
        {
            return ReauthenticateAgain(model);
        }

        var userName = User.Identity?.Name ?? string.Empty;
        if (loginThrottle.IsBlocked(userName))
        {
            await auditTrail.RecordAsync(
                AccountViewModelMapper.ToReauthenticatedAuditRecord(AuditResult.Denied, "For mange mislykkede forsøg på brugernavnet."), cancellationToken);
            return StatusCode(StatusCodes.Status429TooManyRequests);
        }

        var outcome = await twoFactorManager.ReauthenticateAsync(CurrentUserId, model.Password, model.Code, cancellationToken);
        if (outcome.Result != TwoFactorResult.Success)
        {
            loginThrottle.RegisterFailure(userName);
            await auditTrail.RecordAsync(
                AccountViewModelMapper.ToReauthenticatedAuditRecord(AuditResult.Failure, outcome.Result.ToAuditReason()), cancellationToken);
            if (outcome.Result == TwoFactorResult.InvalidPassword)
            {
                ModelState.AddModelError(nameof(model.Password), "Adgangskoden er forkert.");
            }
            else
            {
                ModelState.AddModelError(nameof(model.Code), WrongCode);
            }

            return ReauthenticateAgain(model);
        }

        var user = outcome.User!;
        await UserSignIn.RefreshAsync(HttpContext, user,
            user.TwoFactorEnabled ? UserClaimTypes.MfaMethod : UserClaimTypes.PasswordMethod, timeProvider.GetUtcNow());
        await auditTrail.RecordAsync(AccountViewModelMapper.ToReauthenticatedAuditRecord(AuditResult.Success,
            outcome.UsedRecoveryCode ? AccountViewModelMapper.LoginWithRecoveryCode : null), cancellationToken);
        if (outcome.UsedRecoveryCode)
        {
            await auditTrail.RecordAsync(user.ToRecoveryCodeUsedAuditRecord(outcome.RemainingRecoveryCodes), cancellationToken);
        }

        TempData.SetSuccess(model.Repeat ? "Din identitet er bekræftet. Gentag handlingen." : "Din identitet er bekræftet.");
        return RedirectToLocal(model.ReturnUrl);
    }

    [HttpPost]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await auditTrail.RecordAsync(AccountViewModelMapper.ToLogoutAuditRecord(), cancellationToken);
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        await TwoFactorAuthentication.SignOutAsync(HttpContext);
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

        // Ny security stamp: log ind igen, så cookien stadig er gyldig. Login-metode og -tidspunkt er uændrede.
        await UserSignIn.RefreshAsync(HttpContext, user,
            UserPrincipalFactory.UsedMfa(User) ? UserClaimTypes.MfaMethod : UserClaimTypes.PasswordMethod,
            UserPrincipalFactory.GetAuthenticatedAt(User) ?? DateTimeOffset.UnixEpoch);
        await auditTrail.RecordAsync(AccountViewModelMapper.ToPasswordChangedAuditRecord(AuditResult.Success), cancellationToken);
        TempData.SetSuccess("Din adgangskode er ændret.");
        return RedirectToAction(nameof(HomeController.Index), "Home");
    }

    private Guid CurrentUserId => UserPrincipalFactory.GetUserId(User) ?? Guid.Empty;

    private async Task<IActionResult> CompleteLoginAsync(UserDto user, bool rememberMe, string? returnUrl, string reason, CancellationToken cancellationToken)
    {
        await TwoFactorAuthentication.SignOutAsync(HttpContext);
        await UserSignIn.SignInAsync(HttpContext, user, UserClaimTypes.MfaMethod, timeProvider.GetUtcNow(), rememberMe);
        await auditTrail.RecordAsync(user.ToLoginAuditRecord(reason), cancellationToken);
        return RedirectToLocal(returnUrl);
    }

    /// <summary>Starter tilmeldingen, hvis brugeren i mellemtrinnet stadig er aktiv og har samme security stamp.</summary>
    private async Task<TwoFactorEnrollmentDto?> StartLoginEnrollmentAsync(TwoFactorLoginState state, CancellationToken cancellationToken) =>
        await twoFactorManager.GetUserForLoginAsync(state.UserId, state.SecurityStamp, cancellationToken) is null
            ? null
            : await twoFactorManager.StartEnrollmentAsync(state.UserId, cancellationToken);

    private async Task<bool> IsBlockedAsync(string userName, CancellationToken cancellationToken)
    {
        if (!loginThrottle.IsBlocked(userName))
        {
            return false;
        }

        await auditTrail.RecordAsync(
            AccountViewModelMapper.ToLoginFailedAuditRecord(userName, AuditResult.Denied, "For mange mislykkede forsøg på brugernavnet."),
            cancellationToken);
        return true;
    }

    private async Task RegisterCodeFailureAsync(string userName, TwoFactorResult result, CancellationToken cancellationToken)
    {
        loginThrottle.RegisterFailure(userName);
        await auditTrail.RecordAsync(
            AccountViewModelMapper.ToLoginFailedAuditRecord(userName, AuditResult.Failure, result.ToAuditReason()), cancellationToken);
    }

    /// <summary>Mellemtrinnet er udløbet eller ugyldigt (fx ny adgangskode eller deaktiveret bruger): start forfra.</summary>
    private async Task<IActionResult> RestartLoginAsync(string? returnUrl)
    {
        await TwoFactorAuthentication.SignOutAsync(HttpContext);
        TempData.SetError(StepExpired);
        return RedirectToAction(nameof(Login), new { returnUrl });
    }

    private ViewResult ReauthenticateAgain(ReauthenticateAccountViewModel model)
    {
        model.Password = string.Empty;
        model.Code = string.Empty;
        return View(model);
    }

    private IActionResult RedirectToLocal(string? returnUrl) =>
        Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(HomeController.Index), "Home");
}
