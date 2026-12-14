using keymaster.Extensions;
using keymaster.Infrastructure.Audit;
using keymaster.Infrastructure.Authentication;
using keymaster.Infrastructure.Security;
using keymaster.Managers.TwoFactor.Dtos;
using keymaster.Managers.TwoFactor.Interfaces;
using keymaster.ViewModels.Account;
using keymaster.ViewModels.Shared;
using keymaster.ViewModels.TwoFactor;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace keymaster.Controllers;

/// <summary>
/// Profil → Totrinsbekræftelse: den indloggede brugers egen anden faktor. Alle roller kan bruge siden.
/// Tilmelding, nye gendannelseskoder og frakobling kræver et login eller en genbekræftelse inden for de sidste 15 minutter.
/// </summary>
public class TwoFactorController(
    ITwoFactorManager twoFactorManager,
    LoginThrottle loginThrottle,
    MfaSettings mfaSettings,
    TimeProvider timeProvider,
    IAuditTrail auditTrail) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var status = await twoFactorManager.GetStatusAsync(CurrentUserId, cancellationToken);
        return status is null ? NotFound() : View(status.ToIndexTwoFactorViewModel(IsRequired));
    }

    [HttpGet]
    [RequireRecentAuthentication]
    public async Task<IActionResult> Setup(CancellationToken cancellationToken)
    {
        var enrollment = await twoFactorManager.StartEnrollmentAsync(CurrentUserId, cancellationToken);
        if (enrollment is null)
        {
            return RedirectToAction(nameof(Index));
        }

        return View(new SetupTwoFactorViewModel { Setup = enrollment.ToTotpSetupViewModel() });
    }

    [HttpPost]
    [RequireRecentAuthentication]
    [EnableRateLimiting(LoginRateLimitSettings.PolicyName)]
    public async Task<IActionResult> Setup(SetupTwoFactorViewModel model, CancellationToken cancellationToken)
    {
        var enrollment = await twoFactorManager.StartEnrollmentAsync(CurrentUserId, cancellationToken);
        if (enrollment is null)
        {
            return RedirectToAction(nameof(Index));
        }

        model.Setup = enrollment.ToTotpSetupViewModel();
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var userName = User.Identity?.Name ?? string.Empty;
        if (loginThrottle.IsBlocked(userName))
        {
            return StatusCode(StatusCodes.Status429TooManyRequests);
        }

        var outcome = await twoFactorManager.ConfirmEnrollmentAsync(CurrentUserId, model.Code, loginStamp: null, cancellationToken);
        if (outcome.Result == TwoFactorResult.InvalidCode)
        {
            loginThrottle.RegisterFailure(userName);
            ModelState.AddModelError(nameof(model.Code), "Koden passer ikke. Tjek, at uret på din telefon går rigtigt, og skriv den nyeste kode fra appen.");
            return View(model);
        }

        if (outcome.Result != TwoFactorResult.Success)
        {
            TempData.SetError("Tilmeldingen kunne ikke gennemføres. Prøv igen.");
            return RedirectToAction(nameof(Index));
        }

        // Ny security stamp: andre sessioner (uden kode) bliver logget ud. Denne session fortsætter som et login med kode.
        var user = outcome.User!;
        await UserSignIn.RefreshAsync(HttpContext, user, UserClaimTypes.MfaMethod, timeProvider.GetUtcNow());
        await auditTrail.RecordAsync(user.ToMfaEnabledAuditRecord(), cancellationToken);

        // Koderne vises direkte i svaret (ingen Post/Redirect/Get), så de aldrig ligger i TempData eller en cookie.
        return View("RecoveryCodes", outcome.RecoveryCodes.ToRecoveryCodesViewModel(IndexUrl, "Tilbage til Totrinsbekræftelse"));
    }

    [HttpPost]
    [RequireRecentAuthentication(ReturnAction = nameof(Index))]
    public async Task<IActionResult> RegenerateRecoveryCodes(CancellationToken cancellationToken)
    {
        var codes = await twoFactorManager.RegenerateRecoveryCodesAsync(CurrentUserId, cancellationToken);
        if (codes is null)
        {
            TempData.SetError("Du skal slå totrinsbekræftelse til, før du kan lave gendannelseskoder.");
            return RedirectToAction(nameof(Index));
        }

        await auditTrail.RecordAsync(
            TwoFactorViewModelMapper.ToRecoveryCodesRegeneratedAuditRecord(CurrentUserId, User.Identity?.Name ?? string.Empty), cancellationToken);
        return View("RecoveryCodes", codes.ToRecoveryCodesViewModel(IndexUrl, "Tilbage til Totrinsbekræftelse"));
    }

    [HttpPost]
    [RequireRecentAuthentication(ReturnAction = nameof(Index))]
    public async Task<IActionResult> Disable(CancellationToken cancellationToken)
    {
        if (IsRequired)
        {
            TempData.SetError("Din rolle kræver totrinsbekræftelse, så den kan ikke slås fra.");
            return RedirectToAction(nameof(Index));
        }

        var status = await twoFactorManager.GetStatusAsync(CurrentUserId, cancellationToken);
        if (status is not { Enabled: true })
        {
            return RedirectToAction(nameof(Index));
        }

        var user = await twoFactorManager.DisableAsync(CurrentUserId, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        // Ny security stamp: log ind igen, nu uden kode. Tidspunktet for login er uændret.
        await UserSignIn.RefreshAsync(HttpContext, user, UserClaimTypes.PasswordMethod,
            UserPrincipalFactory.GetAuthenticatedAt(User) ?? DateTimeOffset.UnixEpoch);
        await auditTrail.RecordAsync(user.ToMfaDisabledAuditRecord(), cancellationToken);
        TempData.SetSuccess("Totrinsbekræftelse er slået fra. Dine gendannelseskoder virker ikke længere.");
        return RedirectToAction(nameof(Index));
    }

    private Guid CurrentUserId => UserPrincipalFactory.GetUserId(User) ?? Guid.Empty;

    private bool IsRequired => UserPrincipalFactory.GetRole(User) is { } role && mfaSettings.IsRequiredFor(role);

    private string IndexUrl => Url.Action(nameof(Index)) ?? "/TwoFactor";
}
