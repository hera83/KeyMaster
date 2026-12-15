using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Authentication;
using keymaster.Infrastructure.Secrets;
using keymaster.Infrastructure.TagHelpers;
using keymaster.Infrastructure.Time;
using keymaster.Managers.Keys.Dtos;
using keymaster.Managers.Keys.Interfaces;
using keymaster.Managers.Notifications.Dtos;
using keymaster.Managers.Notifications.Interfaces;
using keymaster.Repositories.RemoteKeys.Dtos;
using keymaster.Repositories.Services.Dtos;
using keymaster.ViewModels.ApiKeys;
using keymaster.ViewModels.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace keymaster.Controllers;

/// <summary>
/// Fælles API-nøgler på services: én nøgle gælder for både REST og MCP. Visning kræver login og adgang til servicen.
/// Ændringer kræver Administrator eller API-administrator (KeyManagement) og adgang til servicen. Rotér og Tilbagekald
/// kræver desuden en genbekræftelse inden for 15 minutter, og overvågningsnøglen kræver Administrator.
/// Den rå nøgle vises kun én gang efter Opret og Rotér (Issued) og ligger indtil da kun i hukommelsen.
/// KeyManager skriver handlingerne i revisionsloggen. Mailregler for en nøgle vises for alle med adgang til servicen og
/// ændres af Administrator og API-administrator (NotificationManager skriver i revisionsloggen).
/// </summary>
public class ApiKeysController(
    IKeyManager keyManager,
    INotificationManager notificationManager,
    ServiceAccess serviceAccess,
    IAuthorizationService authorizationService,
    OneTimeSecretStore oneTimeSecretStore,
    DisplayTimeZone displayTimeZone,
    TimeProvider timeProvider) : Controller
{
    public const int PageSize = 50;

    [HttpGet]
    public async Task<IActionResult> Index(
        string? q, Guid? serviceId, Guid? consumerId, KeyStatus? status, int? expiresWithin, CancellationToken cancellationToken, int page = 1)
    {
        var access = await serviceAccess.GetAsync(User, cancellationToken);
        var search = ApiKeysViewModelMapper.ToSearchRemoteKeysDto(q, serviceId, consumerId, status, page, PageSize, access, Now(), expiresWithin);
        var list = await keyManager.SearchAsync(search, cancellationToken);
        var options = await keyManager.GetFormOptionsAsync(access, cancellationToken);
        return View(list.ToIndexApiKeysViewModel(search, options, await CanManageAsync(), displayTimeZone));
    }

    /// <summary>Servicens side, fanen API-nøgler.</summary>
    [HttpGet]
    public async Task<IActionResult> Service(Guid id, CancellationToken cancellationToken, int page = 1)
    {
        var (service, denied) = await GetAuthorizedServiceAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        var access = await serviceAccess.GetAsync(User, cancellationToken);
        var search = ApiKeysViewModelMapper.ToSearchRemoteKeysDto(null, id, null, null, page, PageSize, access, Now());
        var list = await keyManager.SearchAsync(search, cancellationToken);
        var monitorKey = await keyManager.GetMonitorKeyAsync(id, cancellationToken);
        return View(service!.ToServiceApiKeysViewModel(
            list, monitorKey, await CanManageAsync(), await IsAdministratorAsync(), displayTimeZone, Now(), Url.Action(nameof(Service), new { id, page })));
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var (key, denied) = await GetAuthorizedKeyAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        var canManage = await CanManageAsync();
        return View(key!.ToDetailsApiKeysViewModel(canManage, canManage, displayTimeZone, Now()));
    }

    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.KeyManagement)]
    public async Task<IActionResult> Create(Guid? serviceId, CancellationToken cancellationToken)
    {
        var options = await keyManager.GetFormOptionsAsync(await serviceAccess.GetAsync(User, cancellationToken), cancellationToken);
        return View(options.ToCreateApiKeysViewModel(serviceId, displayTimeZone, Now()));
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.KeyManagement)]
    public async Task<IActionResult> Create(CreateApiKeysViewModel model, CancellationToken cancellationToken)
    {
        var options = await keyManager.GetFormOptionsAsync(await serviceAccess.GetAsync(User, cancellationToken), cancellationToken);
        ServiceDto? service = null;
        if (model.ServiceId is { } serviceId)
        {
            (service, var denied) = await GetAuthorizedServiceAsync(serviceId, cancellationToken);
            if (denied is ForbidResult)
            {
                return denied;
            }
            if (service is null)
            {
                ModelState.AddModelError(nameof(model.ServiceId), "Servicen findes ikke.");
            }
        }
        ValidateDate(model.ValidThrough, nameof(model.ValidThrough));

        if (!ModelState.IsValid)
        {
            return CreateView(model, options);
        }

        var result = await keyManager.CreateAsync(model.ToCreateKeyDto(displayTimeZone), cancellationToken);
        switch (result.Status)
        {
            case KeyActionStatus.Succeeded:
                var token = oneTimeSecretStore.Put(CurrentUserId(), result.Secret!, result.KeyId!.Value, result.KeyName!,
                    ApiKeysViewModelMapper.ServiceText(service!.Name, service.Environment), isRotation: false);
                return RedirectToAction(nameof(Issued), new { id = token });
            case KeyActionStatus.UnknownOutcome:
                TempData.SetError(result.Message);
                return RedirectToAction(nameof(Service), new { id = service!.Id });
            case KeyActionStatus.NotFound:
                ModelState.AddModelError(nameof(model.ServiceId), result.Message);
                return CreateView(model, options);
            default:
                ModelState.AddModelError(string.Empty, result.Message);
                return CreateView(model, options);
        }
    }

    /// <summary>
    /// Engangsvisningen af en ny eller roteret nøgle. Nøglen fjernes fra hukommelsen, når siden vises, så den kan ikke vises igen,
    /// heller ikke ved genindlæsning. Svaret må ikke caches.
    /// </summary>
    [HttpGet]
    public IActionResult Issued(string id)
    {
        Response.Headers.CacheControl = "no-store";
        Response.Headers.Pragma = "no-cache";
        return View(oneTimeSecretStore.Take(id, CurrentUserId()).ToIssuedApiKeysViewModel());
    }

    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.KeyManagement)]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var (key, denied) = await GetAuthorizedKeyAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        var options = await keyManager.GetFormOptionsAsync(await serviceAccess.GetAsync(User, cancellationToken), cancellationToken);
        return View(key!.ToEditApiKeysViewModel(options, displayTimeZone, Now()));
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.KeyManagement)]
    public async Task<IActionResult> Edit(Guid id, EditApiKeysViewModel model, CancellationToken cancellationToken)
    {
        var (key, denied) = await GetAuthorizedKeyAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        if (model.ValidThrough != displayTimeZone.ValidThrough(key!.Key.ExpiresAt))
        {
            ValidateDate(model.ValidThrough, nameof(model.ValidThrough));
        }
        if (!ModelState.IsValid)
        {
            return await EditView(model, key, cancellationToken);
        }

        var result = await keyManager.UpdateAsync(id, model.ToKeyFieldsDto(displayTimeZone), model.ExpectedVersion, cancellationToken);
        switch (result.Status)
        {
            case KeyActionStatus.Succeeded:
                TempData.SetSuccess(result.Message);
                return RedirectToAction(nameof(Details), new { id });
            case KeyActionStatus.NotFound:
                return NotFound();
            case KeyActionStatus.Conflict:
                TempData.SetError(result.Message);
                return RedirectToAction(nameof(Edit), new { id });
            case KeyActionStatus.Invalid or KeyActionStatus.Failed or KeyActionStatus.Busy or KeyActionStatus.NotConfigured:
                ModelState.AddModelError(string.Empty, result.Message);
                return await EditView(model, key, cancellationToken);
            default:
                TempData.SetError(result.Message);
                return RedirectToAction(nameof(Details), new { id });
        }
    }

    /// <summary>
    /// Mailregler for nøglen: regeltilstand (arv, egen regel eller slået fra), de planlagte påmindelser med modtagere og
    /// nøglens seneste mails. Visning kræver adgang til servicen, ændringer også Administrator eller API-administrator.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> MailRules(Guid id, CancellationToken cancellationToken)
    {
        var (key, denied) = await GetAuthorizedKeyAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        var rule = await notificationManager.GetRuleAsync(NotificationProfileScope.Key, id, cancellationToken);
        if (rule is null)
        {
            return NotFound();
        }

        var canEdit = !ApiKeysViewModelMapper.IsMailRulesClosed(key!) && await CanManageAsync();
        return await MailRulesView(key!, rule.ToNotificationRuleFormViewModel(canEdit), cancellationToken);
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.KeyManagement)]
    public async Task<IActionResult> MailRules(Guid id, [Bind(Prefix = "Form")] NotificationRuleFormViewModel form, CancellationToken cancellationToken)
    {
        var (key, denied) = await GetAuthorizedKeyAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        if (ApiKeysViewModelMapper.IsMailRulesClosed(key!))
        {
            TempData.SetError($"{key!.Key.Name} er fjernet eller tilbagekaldt og får ingen mails, så mailreglerne kan ikke ændres.");
            return RedirectToAction(nameof(MailRules), new { id });
        }

        var rule = await notificationManager.GetRuleAsync(NotificationProfileScope.Key, id, cancellationToken);
        if (rule is null)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var result = await notificationManager.SaveRuleAsync(
                NotificationProfileScope.Key, id, form.ToSaveNotificationRuleDto(), form.ConcurrencyStamp, cancellationToken);
            switch (result.Result)
            {
                case NotificationRuleResult.Success:
                    TempData.SetSuccess($"Mailreglerne for {key!.Key.Name} er gemt ({form.Mode.GetDisplayName()}).");
                    return RedirectToAction(nameof(MailRules), new { id });
                case NotificationRuleResult.NotFound:
                    return NotFound();
                case NotificationRuleResult.Invalid:
                    ModelState.AddModelError($"Form.{result.Field}", result.Message ?? "Ugyldig værdi.");
                    break;
                default:
                    ModelState.AddModelError(string.Empty, "Mailreglerne er ændret af en anden, siden du åbnede siden. Indlæs siden igen, og gentag ændringen.");
                    break;
            }
        }

        return await MailRulesView(key!, form.WithDisplay(rule, canEdit: true), cancellationToken);
    }

    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.KeyManagement)]
    public async Task<IActionResult> Renew(Guid id, CancellationToken cancellationToken)
    {
        var (key, denied) = await GetAuthorizedKeyAsync(id, cancellationToken);
        return denied ?? View(key!.ToRenewApiKeysViewModel(displayTimeZone, Now()));
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.KeyManagement)]
    public async Task<IActionResult> Renew(Guid id, RenewApiKeysViewModel model, CancellationToken cancellationToken)
    {
        var (key, denied) = await GetAuthorizedKeyAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        ValidateDate(model.ValidThrough, nameof(model.ValidThrough));
        if (!ModelState.IsValid)
        {
            model.FillHeader(key!, displayTimeZone, Now());
            return View(model);
        }

        var result = await keyManager.RenewAsync(id, displayTimeZone.EndOfDayUtc(model.ValidThrough!.Value), model.ExpectedVersion, cancellationToken);
        if (result.Status is KeyActionStatus.Invalid or KeyActionStatus.Failed or KeyActionStatus.Busy)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            model.FillHeader(key!, displayTimeZone, Now());
            return View(model);
        }

        return ToDetails(result, id);
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.KeyManagement)]
    public async Task<IActionResult> Deactivate(
        Guid id, [FromForm] long expectedVersion, [FromForm(Name = ConfirmTagHelper.ReasonField)] string? reason,
        CancellationToken cancellationToken)
    {
        var (_, denied) = await GetAuthorizedKeyAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }
        if (string.IsNullOrWhiteSpace(reason))
        {
            TempData.SetError("Skriv en begrundelse for at deaktivere nøglen.");
            return RedirectToAction(nameof(Details), new { id });
        }

        return ToDetails(await keyManager.SetActiveAsync(id, active: false, reason, expectedVersion, cancellationToken), id);
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.KeyManagement)]
    public async Task<IActionResult> Reactivate(Guid id, [FromForm] long expectedVersion, CancellationToken cancellationToken)
    {
        var (_, denied) = await GetAuthorizedKeyAsync(id, cancellationToken);
        return denied ?? ToDetails(await keyManager.SetActiveAsync(id, active: true, null, expectedVersion, cancellationToken), id);
    }

    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.KeyManagement)]
    [RequireRecentAuthentication]
    public async Task<IActionResult> Rotate(Guid id, CancellationToken cancellationToken)
    {
        var (key, denied) = await GetAuthorizedKeyAsync(id, cancellationToken);
        return denied ?? View(key!.ToKeyConfirmationViewModel<RotateApiKeysViewModel>());
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.KeyManagement)]
    [RequireRecentAuthentication]
    public async Task<IActionResult> Rotate(Guid id, RotateApiKeysViewModel model, CancellationToken cancellationToken)
    {
        var (key, denied) = await GetAuthorizedKeyAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }
        if (!ModelState.IsValid)
        {
            model.FillHeader(key!);
            return View(model);
        }

        var result = await keyManager.RotateAsync(id, model.Reason, model.ExpectedVersion, cancellationToken);
        if (result.IsSuccess && result.Secret is not null)
        {
            var token = oneTimeSecretStore.Put(CurrentUserId(), result.Secret, id, result.KeyName!,
                ApiKeysViewModelMapper.ServiceText(key!.Service.Name, key.Service.Environment), isRotation: true);
            return RedirectToAction(nameof(Issued), new { id = token });
        }
        if (result.Status is KeyActionStatus.Failed or KeyActionStatus.Busy)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            model.FillHeader(key!);
            return View(model);
        }

        return ToDetails(result, id);
    }

    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.KeyManagement)]
    [RequireRecentAuthentication]
    public async Task<IActionResult> Revoke(Guid id, CancellationToken cancellationToken)
    {
        var (key, denied) = await GetAuthorizedKeyAsync(id, cancellationToken);
        return denied ?? View(key!.ToKeyConfirmationViewModel<RevokeApiKeysViewModel>());
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.KeyManagement)]
    [RequireRecentAuthentication]
    public async Task<IActionResult> Revoke(Guid id, RevokeApiKeysViewModel model, CancellationToken cancellationToken)
    {
        var (key, denied) = await GetAuthorizedKeyAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }
        if (ModelState.IsValid && !string.Equals(model.ConfirmName.Trim(), key!.Key.Name, StringComparison.Ordinal))
        {
            ModelState.AddModelError(nameof(model.ConfirmName), "Navnet passer ikke med nøglens navn.");
        }
        if (!ModelState.IsValid)
        {
            model.FillHeader(key!);
            model.ConfirmName = string.Empty;
            return View(model);
        }

        var result = await keyManager.RevokeAsync(id, model.Reason, model.ExpectedVersion, cancellationToken);
        if (result.Status is KeyActionStatus.Failed or KeyActionStatus.Busy)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            model.FillHeader(key!);
            model.ConfirmName = string.Empty;
            return View(model);
        }

        return ToDetails(result, id);
    }

    /// <summary>
    /// Skift overvågningsnøgle: KeyMaster roterer sin egen overvågningsnøgle på servicen eller opretter den. Værdien gemmes
    /// i secret store og vises aldrig. returnUrl (query) sender tilbage til en lokal side, fx Overblik eller fanen MCP.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [RequireRecentAuthentication(ReturnAction = nameof(Service), KeepId = true, AllowReturnUrl = true)]
    public async Task<IActionResult> ChangeMonitorKey(Guid id, [FromQuery] string? returnUrl, CancellationToken cancellationToken)
    {
        var (_, denied) = await GetAuthorizedServiceAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        var result = await keyManager.ChangeMonitorKeyAsync(id, cancellationToken);
        if (result.Status == KeyActionStatus.NotFound)
        {
            return NotFound();
        }

        if (result.IsSuccess)
        {
            TempData.SetSuccess(result.Message);
        }
        else
        {
            TempData.SetError(result.Message);
        }

        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Service), new { id });
    }

    private IActionResult ToDetails(KeyActionResultDto result, Guid id)
    {
        if (result.Status == KeyActionStatus.NotFound)
        {
            return NotFound();
        }

        if (result.IsSuccess)
        {
            TempData.SetSuccess(result.Message);
        }
        else
        {
            TempData.SetError(result.Message);
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private ViewResult CreateView(CreateApiKeysViewModel model, KeyFormOptionsDto options)
    {
        model.FillOptions(options, displayTimeZone, Now());
        return View(model);
    }

    private async Task<ViewResult> EditView(EditApiKeysViewModel model, KeyDetailsDto key, CancellationToken cancellationToken)
    {
        var options = await keyManager.GetFormOptionsAsync(await serviceAccess.GetAsync(User, cancellationToken), cancellationToken);
        model.FillHeader(key, options, displayTimeZone, Now());
        return View(model);
    }

    private async Task<IActionResult> MailRulesView(KeyDetailsDto key, NotificationRuleFormViewModel form, CancellationToken cancellationToken)
    {
        var plan = await notificationManager.GetKeyPlanAsync(key.Key.Id, cancellationToken);
        if (plan is null)
        {
            return NotFound();
        }

        var canOpenMails = (await authorizationService.AuthorizeAsync(User, AuthorizationPolicies.Operations)).Succeeded;
        return View(nameof(MailRules), key.ToMailRulesApiKeysViewModel(plan, form, canOpenMails, displayTimeZone));
    }

    /// <summary>En valgt udløbsdato skal være i dag eller senere (nøglen er gyldig til og med datoen).</summary>
    private void ValidateDate(DateOnly? validThrough, string field)
    {
        if (validThrough is { } date && date < displayTimeZone.Today(Now()))
        {
            ModelState.AddModelError(field, "Udløbsdatoen skal være i dag eller senere.");
        }
    }

    /// <summary>Henter nøglen og kontrollerer adgangen til dens service. 404, hvis den ikke findes, og "Ingen adgang" uden adgang.</summary>
    private async Task<(KeyDetailsDto? Key, IActionResult? Denied)> GetAuthorizedKeyAsync(Guid id, CancellationToken cancellationToken)
    {
        var key = await keyManager.GetAsync(id, cancellationToken);
        if (key is null)
        {
            return (null, NotFound());
        }

        return await CanAccessAsync(key.Service) ? (key, null) : (null, Forbid());
    }

    private async Task<(ServiceDto? Service, IActionResult? Denied)> GetAuthorizedServiceAsync(Guid id, CancellationToken cancellationToken)
    {
        var service = await keyManager.GetServiceAsync(id, cancellationToken);
        if (service is null)
        {
            return (null, NotFound());
        }

        return await CanAccessAsync(service) ? (service, null) : (null, Forbid());
    }

    private async Task<bool> CanAccessAsync(ServiceDto service) =>
        (await authorizationService.AuthorizeAsync(User, new ServiceResource(service.Id, service.Environment), AuthorizationPolicies.ServiceAccess))
        .Succeeded;

    private async Task<bool> CanManageAsync() =>
        (await authorizationService.AuthorizeAsync(User, AuthorizationPolicies.KeyManagement)).Succeeded;

    private async Task<bool> IsAdministratorAsync() =>
        (await authorizationService.AuthorizeAsync(User, AuthorizationPolicies.AdminOnly)).Succeeded;

    private Guid CurrentUserId() => UserPrincipalFactory.GetUserId(User) ?? Guid.Empty;

    private DateTime Now() => timeProvider.GetUtcNow().UtcDateTime;
}
