using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Authentication;
using keymaster.Infrastructure.TagHelpers;
using keymaster.Infrastructure.Time;
using keymaster.Managers.Mail.Dtos;
using keymaster.Managers.Mail.Interfaces;
using keymaster.Repositories.NotificationJobs.Dtos;
using keymaster.ViewModels.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace keymaster.Controllers;

/// <summary>
/// Notifikationer: mailkøen, historikken og detaljerne for én mail. Kræver Administrator eller Drift (Operations), og mails om
/// en service vises kun med adgang til servicen. Mails uden service (testmails) kan alle med Operations se.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.Operations)]
public class NotificationsController(
    IMailManager mailManager,
    ServiceAccess serviceAccess,
    IAuthorizationService authorizationService,
    DisplayTimeZone displayTimeZone) : Controller
{
    public const int PageSize = 50;

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? state, CancellationToken cancellationToken, int page = 1)
    {
        var access = await serviceAccess.GetAsync(User, cancellationToken);
        var stateFilter = NotificationsViewModelMapper.ParseState(state, NotificationsViewModelMapper.QueueStates);
        var list = await mailManager.SearchAsync(access, NotificationsViewModelMapper.ToQueueSearchDto(q, stateFilter, page, PageSize), cancellationToken);
        return View(list.ToIndexNotificationsViewModel(q, stateFilter, await HasPolicyAsync(AuthorizationPolicies.AdminOnly)));
    }

    [HttpGet]
    public async Task<IActionResult> History(string? q, string? state, DateOnly? from, DateOnly? to, CancellationToken cancellationToken, int page = 1)
    {
        var access = await serviceAccess.GetAsync(User, cancellationToken);
        var stateFilter = NotificationsViewModelMapper.ParseState(state, Enum.GetValues<NotificationJobState>());
        var search = NotificationsViewModelMapper.ToHistorySearchDto(q, stateFilter, from, to, page, PageSize, displayTimeZone);
        var list = await mailManager.SearchAsync(access, search, cancellationToken);
        return View(list.ToHistoryNotificationsViewModel(q, stateFilter, from, to));
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var (job, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        var details = await mailManager.GetDetailsAsync(job!.Id, cancellationToken);
        return details is null ? NotFound() : View(details.ToDetailsNotificationsViewModel(canOperate: true));
    }

    /// <summary>Sender mailen igen fra start (Genforsøg, Opgivet eller Fejlet).</summary>
    [HttpPost]
    public async Task<IActionResult> Retry(Guid id, CancellationToken cancellationToken)
    {
        var (_, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        var result = await mailManager.RetryAsync(id, cancellationToken);
        switch (result.Result)
        {
            case MailActionResult.NotFound:
                return NotFound();
            case MailActionResult.InvalidState:
                TempData.SetError("Mailen kan ikke sendes igen, fordi den er sendt, annulleret eller ved at blive sendt.");
                break;
            default:
                TempData.SetSuccess("Mailen er lagt i kø igen og sendes inden for et halvt minut, når SMTP er sat op.");
                break;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>Annullerer en mail, der venter. Kræver en begrundelse fra ConfirmAction.</summary>
    [HttpPost]
    public async Task<IActionResult> Cancel(Guid id, [FromForm(Name = ConfirmTagHelper.ReasonField)] string? reason, CancellationToken cancellationToken)
    {
        var (_, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 3)
        {
            TempData.SetError("Mailen blev ikke annulleret, fordi begrundelsen mangler.");
            return RedirectToAction(nameof(Details), new { id });
        }

        var result = await mailManager.CancelAsync(id, reason.Trim(), cancellationToken);
        switch (result.Result)
        {
            case MailActionResult.NotFound:
                return NotFound();
            case MailActionResult.InvalidState:
                TempData.SetError("Mailen kan ikke annulleres, fordi den er sendt, annulleret eller ved at blive sendt.");
                break;
            case MailActionResult.Invalid:
                TempData.SetError(result.Message ?? "Begrundelsen er ikke gyldig.");
                break;
            default:
                TempData.SetSuccess("Mailen er annulleret og bliver ikke sendt.");
                break;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>Mailen, når brugeren har adgang til dens service. Mails uden service kan alle med Operations se.</summary>
    private async Task<(NotificationJobDto? Job, IActionResult? Denied)> GetAuthorizedAsync(Guid id, CancellationToken cancellationToken)
    {
        var job = await mailManager.GetByIdAsync(id, cancellationToken);
        if (job is null)
        {
            return (null, NotFound());
        }

        if (job.ServiceId is not { } serviceId || job.ServiceEnvironment is not { } environment)
        {
            return (job, null);
        }

        var access = await authorizationService.AuthorizeAsync(User, new ServiceResource(serviceId, environment), AuthorizationPolicies.ServiceAccess);
        return access.Succeeded ? (job, null) : (null, Forbid());
    }

    private async Task<bool> HasPolicyAsync(string policy) =>
        (await authorizationService.AuthorizeAsync(User, policy)).Succeeded;
}
