using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Audit;
using keymaster.Infrastructure.Authentication;
using keymaster.Infrastructure.Outbound;
using keymaster.Infrastructure.Workers;
using keymaster.Managers.Incidents.Interfaces;
using keymaster.Managers.Keys.Interfaces;
using keymaster.Managers.KeySync.Dtos;
using keymaster.Managers.KeySync.Interfaces;
using keymaster.Managers.Monitoring.Interfaces;
using keymaster.Managers.Notifications.Dtos;
using keymaster.Managers.Notifications.Interfaces;
using keymaster.Managers.Services.Dtos;
using keymaster.Managers.Services.Interfaces;
using keymaster.Repositories.Services.Dtos;
using keymaster.ViewModels.Services;
using keymaster.ViewModels.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace keymaster.Controllers;

/// <summary>
/// Service-registret. Listen og servicens side kræver adgang til servicen (Administrator, servicens miljø eller servicen selv).
/// Registrering, rettelse, nøgler, test af Master Key, arkivering, gendannelse og pause kræver Administrator og en genbekræftelse
/// inden for 15 minutter. Synkronisér nu kræver Administrator eller API-administrator.
/// Alle ændringer skrives i revisionsloggen. Nøglernes værdier vises aldrig.
/// </summary>
public class ServicesController(
    IServiceManager serviceManager,
    IKeySyncManager keySyncManager,
    IMonitoringManager monitoringManager,
    IIncidentManager incidentManager,
    INotificationManager notificationManager,
    IKeyManager keyManager,
    WorkerSettings workerSettings,
    ServiceAccess serviceAccess,
    IAuthorizationService authorizationService,
    IAuditTrail auditTrail) : Controller
{
    public const int PageSize = 50;
    public const int RecentSyncRuns = 10;

    [HttpGet]
    public async Task<IActionResult> Index(
        string? q, ServiceEnvironment? environment, string? group, ServiceStatus? status, string? owner,
        CancellationToken cancellationToken, int page = 1)
    {
        var access = await serviceAccess.GetAsync(User, cancellationToken);
        var search = ServicesViewModelMapper.ToSearchServicesDto(q, environment, group, status, owner, page, PageSize, access);
        var result = await serviceManager.SearchAsync(search, cancellationToken);
        var options = await serviceManager.GetFilterOptionsAsync(access, cancellationToken);
        var statuses = await monitoringManager.GetInterfaceStatusesAsync([.. result.Items.Select(x => x.Id)], cancellationToken);
        return View(result.ToIndexServicesViewModel(search, options, await CanManageAsync(), statuses));
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var (service, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        var statuses = await monitoringManager.GetInterfaceStatusesAsync([id], cancellationToken);
        var monitorKey = await keyManager.GetMonitorKeyAsync(id, cancellationToken);
        return View(service!.ToDetailsServicesViewModel(
            await CanManageAsync(), statuses.GetValueOrDefault(id), monitorKey, Url.Action(nameof(Details), new { id })));
    }

    /// <summary>Fanen KeyController: forbindelse, Master Key, seneste test og synkronisering.</summary>
    [HttpGet]
    public async Task<IActionResult> KeyController(Guid id, CancellationToken cancellationToken)
    {
        var (service, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        var overview = await keySyncManager.GetOverviewAsync(id, RecentSyncRuns, cancellationToken);
        var canManageKeys = (await authorizationService.AuthorizeAsync(User, AuthorizationPolicies.KeyManagement)).Succeeded;
        return View(service!.ToKeyControllerServicesViewModel(overview, await CanManageAsync(), canManageKeys, workerSettings.SyncInterval));
    }

    /// <summary>Fanen Historik: hændelser, synkroniseringer og handlinger i revisionsloggen for servicen, nyeste først.</summary>
    [HttpGet]
    public async Task<IActionResult> History(Guid id, CancellationToken cancellationToken)
    {
        var (service, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        var entries = await incidentManager.GetServiceHistoryAsync(id, cancellationToken);
        return View(service!.ToHistoryServicesViewModel(entries, await CanManageAsync()));
    }

    /// <summary>
    /// Mailregler for servicens nøgler: Arv (standarden), Overskriv eller Slået fra. Alle med adgang til servicen kan se dem.
    /// Administrator og API-administrator kan ændre dem.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> MailRules(Guid id, CancellationToken cancellationToken)
    {
        var (service, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        var rule = await notificationManager.GetRuleAsync(NotificationProfileScope.Service, id, cancellationToken);
        if (rule is null)
        {
            return NotFound();
        }

        var canEdit = service!.Status != ServiceStatus.Archived && await CanManageKeysAsync();
        return View(service.ToMailRulesServicesViewModel(rule.ToNotificationRuleFormViewModel(canEdit)));
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.KeyManagement)]
    public async Task<IActionResult> MailRules(Guid id, [Bind(Prefix = "Form")] NotificationRuleFormViewModel form, CancellationToken cancellationToken)
    {
        var (service, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        if (service!.Status == ServiceStatus.Archived)
        {
            return ArchivedRedirect(service);
        }

        var rule = await notificationManager.GetRuleAsync(NotificationProfileScope.Service, id, cancellationToken);
        if (rule is null)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var result = await notificationManager.SaveRuleAsync(
                NotificationProfileScope.Service, id, form.ToSaveNotificationRuleDto(), form.ConcurrencyStamp, cancellationToken);
            switch (result.Result)
            {
                case NotificationRuleResult.Success:
                    TempData.SetSuccess($"Mailreglerne for {ServicesViewModelMapper.Summary(service)} er gemt ({form.Mode.GetDisplayName()}).");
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

        return View(service.ToMailRulesServicesViewModel(form.WithDisplay(rule, canEdit: true)));
    }

    /// <summary>
    /// Tester Master Key mod KeyController (GetAll, kun læsning). En Kladde bliver Aktiv og synkroniseres, når testen lykkes.
    /// Nøglen hentes i secret store på serveren og vises aldrig.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [RequireRecentAuthentication(ReturnAction = nameof(KeyController), KeepId = true)]
    public async Task<IActionResult> TestMasterKey(Guid id, CancellationToken cancellationToken)
    {
        var (service, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        var result = await keySyncManager.TestMasterKeyAsync(id, cancellationToken);
        var summary = ServicesViewModelMapper.Summary(service!);
        switch (result.Status)
        {
            case MasterKeyTestStatus.NotFound:
                return NotFound();
            case MasterKeyTestStatus.InvalidStatus:
                return ArchivedRedirect(service!);
            case MasterKeyTestStatus.NotConfigured:
                TempData.SetError($"Master Key for {summary} kan ikke testes. {result.Message}");
                break;
            case MasterKeyTestStatus.Failed:
                TempData.SetError($"Testen af Master Key for {summary} fejlede: {result.Outcome!.Value.GetDisplayName()}. {result.Message}");
                break;
            default:
                var text = $"Master Key for {summary} er godkendt af KeyController. Servicen har {result.KeyCount} nøgler.";
                if (result.Activated)
                {
                    text += " Servicen er nu aktiv.";
                    text += result.Sync?.Status == KeySyncStatus.Succeeded
                        ? $" Nøglerne er synkroniseret: {ServicesViewModelMapper.KeySyncText(result.Sync)}"
                        : $" Den første synkronisering lykkedes ikke: {result.Sync?.Message}";
                }

                TempData.SetSuccess(text);
                break;
        }

        return RedirectToAction(nameof(KeyController), new { id });
    }

    /// <summary>Synkroniserer servicens nøgler nu. Kun et komplet svar skrives, og en fejl sletter intet. returnUrl sender tilbage til en lokal side (fx fanen API-nøgler).</summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.KeyManagement)]
    public async Task<IActionResult> Sync(Guid id, [FromForm] string? returnUrl, CancellationToken cancellationToken)
    {
        var (service, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        var result = await keySyncManager.SyncAsync(id, SyncTrigger.Manual, cancellationToken);
        var summary = ServicesViewModelMapper.Summary(service!);
        switch (result.Status)
        {
            case KeySyncStatus.NotFound:
                return NotFound();
            case KeySyncStatus.Succeeded:
                TempData.SetSuccess($"Nøglerne for {summary} er synkroniseret: {ServicesViewModelMapper.KeySyncText(result)}");
                break;
            case KeySyncStatus.Failed:
                TempData.SetError($"Synkroniseringen af {summary} fejlede: {result.Outcome!.Value.GetDisplayName()}. {result.Message} Kopien af nøglerne er bevaret og markeret forældet.");
                break;
            default:
                TempData.SetError($"{summary} blev ikke synkroniseret. {result.Message}");
                break;
        }

        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(KeyController), new { id });
    }

    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [RequireRecentAuthentication]
    public IActionResult Register() => View(new RegisterServicesViewModel());

    /// <summary>Registrerer servicen som Kladde. Med knappen Udfyld (fill) udfyldes URL'erne ud fra projekttypen uden at gemme.</summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [RequireRecentAuthentication]
    public async Task<IActionResult> Register(RegisterServicesViewModel model, [FromForm] string? fill, CancellationToken cancellationToken)
    {
        if (fill is not null)
        {
            return FillUrls(model);
        }

        if (!ModelState.IsValid)
        {
            return RegisterView(model);
        }

        var (result, service) = await serviceManager.RegisterAsync(model.ToSaveServiceDto(), model.MasterKey, model.MonitorKey, cancellationToken);
        if (result != SaveServiceResult.Success)
        {
            AddSaveError(result);
            return RegisterView(model);
        }

        await auditTrail.RecordAsync(service!.ToRegisteredAuditRecord(), cancellationToken);
        TempData.SetSuccess($"Servicen {ServicesViewModelMapper.Summary(service!)} er registreret som kladde. Master Key er gemt krypteret.");
        return RedirectToAction(nameof(Details), new { id = service!.Id });
    }

    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [RequireRecentAuthentication]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var (service, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        return service!.Status == ServiceStatus.Archived ? ArchivedRedirect(service) : View(service.ToEditServicesViewModel());
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [RequireRecentAuthentication]
    public async Task<IActionResult> Edit(Guid id, EditServicesViewModel model, [FromForm] string? fill, CancellationToken cancellationToken)
    {
        var (existing, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }
        if (existing!.Status == ServiceStatus.Archived)
        {
            return ArchivedRedirect(existing);
        }

        model.Id = id;
        if (fill is not null)
        {
            return FillUrls(model);
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var (result, updated) = await serviceManager.UpdateAsync(id, model.ToSaveServiceDto(), model.ConcurrencyStamp, cancellationToken);
        switch (result)
        {
            case SaveServiceResult.NotFound:
                return NotFound();
            case SaveServiceResult.InvalidStatus:
                return ArchivedRedirect(existing);
            case not SaveServiceResult.Success:
                AddSaveError(result);
                return View(model);
        }

        var record = existing.ToUpdatedAuditRecord(updated!);
        if (record.Changes is not null)
        {
            await auditTrail.RecordAsync(record, cancellationToken);
        }

        TempData.SetSuccess($"Servicen {ServicesViewModelMapper.Summary(updated!)} er gemt.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [RequireRecentAuthentication]
    public async Task<IActionResult> MasterKey(Guid id, CancellationToken cancellationToken)
    {
        var (service, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        return service!.Status == ServiceStatus.Archived ? ArchivedRedirect(service) : View(service.ToMasterKeyServicesViewModel());
    }

    /// <summary>Skifter Master Key i secret store. Ændrer kun KeyMasters kopi: nøglen på servicen skiftes på servicen selv.</summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [RequireRecentAuthentication]
    public async Task<IActionResult> MasterKey(Guid id, MasterKeyServicesViewModel model, CancellationToken cancellationToken)
    {
        var (service, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        if (!ModelState.IsValid)
        {
            return View(service!.ToMasterKeyServicesViewModel());
        }

        var result = await serviceManager.ReplaceMasterKeyAsync(id, model.MasterKey, cancellationToken);
        switch (result)
        {
            case ServiceKeyResult.NotFound:
                return NotFound();
            case ServiceKeyResult.InvalidStatus:
                return ArchivedRedirect(service!);
        }

        await auditTrail.RecordAsync(service!.ToMasterKeyReplacedAuditRecord(), cancellationToken);
        TempData.SetSuccess($"Master Key for {ServicesViewModelMapper.Summary(service!)} er skiftet. Den gamle værdi er overskrevet.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [RequireRecentAuthentication]
    public async Task<IActionResult> MonitorKey(Guid id, CancellationToken cancellationToken)
    {
        var (service, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        return service!.Status == ServiceStatus.Archived ? ArchivedRedirect(service) : View(await MonitorKeyViewAsync(service, cancellationToken));
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [RequireRecentAuthentication]
    public async Task<IActionResult> MonitorKey(Guid id, MonitorKeyServicesViewModel model, CancellationToken cancellationToken)
    {
        var (service, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        if (!ModelState.IsValid)
        {
            return View(await MonitorKeyViewAsync(service!, cancellationToken));
        }

        var result = await serviceManager.SetMonitorKeyAsync(id, model.MonitorKey, cancellationToken);
        switch (result)
        {
            case ServiceKeyResult.NotFound:
                return NotFound();
            case ServiceKeyResult.InvalidStatus:
                return ArchivedRedirect(service!);
        }

        var change = result == ServiceKeyResult.Added ? "tilføjet" : "ny værdi gemt i secret store";
        await auditTrail.RecordAsync(service!.ToMonitorKeyChangedAuditRecord(change), cancellationToken);
        TempData.SetSuccess($"Overvågningsnøglen for {ServicesViewModelMapper.Summary(service!)} er gemt.");
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>Siden Overvågningsnøgle med knappen Skift overvågningsnøgle, der sender tilbage til Overblik.</summary>
    private async Task<MonitorKeyServicesViewModel> MonitorKeyViewAsync(ServiceDto service, CancellationToken cancellationToken) =>
        service.ToMonitorKeyServicesViewModel(
            await keyManager.GetMonitorKeyAsync(service.Id, cancellationToken), Url.Action(nameof(Details), new { id = service.Id }));

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [RequireRecentAuthentication(ReturnAction = nameof(MonitorKey), KeepId = true)]
    public async Task<IActionResult> RemoveMonitorKey(Guid id, CancellationToken cancellationToken)
    {
        var (service, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        var result = await serviceManager.RemoveMonitorKeyAsync(id, cancellationToken);
        switch (result)
        {
            case ServiceKeyResult.NotFound:
                return NotFound();
            case ServiceKeyResult.InvalidStatus:
                return ArchivedRedirect(service!);
            case ServiceKeyResult.NotSet:
                TempData.SetError($"{ServicesViewModelMapper.Summary(service!)} har ingen overvågningsnøgle.");
                return RedirectToAction(nameof(Details), new { id });
        }

        await auditTrail.RecordAsync(service!.ToMonitorKeyChangedAuditRecord("fjernet"), cancellationToken);
        TempData.SetSuccess($"Overvågningsnøglen for {ServicesViewModelMapper.Summary(service!)} er fjernet og slettet.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [RequireRecentAuthentication]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        var (service, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        return service!.Status == ServiceStatus.Archived ? ArchivedRedirect(service) : View(service.ToArchiveServicesViewModel());
    }

    /// <summary>Arkiverer servicen med en begrundelse. Intet slettes, og servicen kan gendannes.</summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [RequireRecentAuthentication]
    public async Task<IActionResult> Archive(Guid id, ArchiveServicesViewModel model, CancellationToken cancellationToken)
    {
        var (service, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        if (!ModelState.IsValid)
        {
            return View(service!.ToArchiveServicesViewModel(model.Reason));
        }

        var (result, archived) = await serviceManager.ArchiveAsync(id, model.Reason, cancellationToken);
        switch (result)
        {
            case SaveServiceResult.NotFound:
                return NotFound();
            case not SaveServiceResult.Success:
                return ArchivedRedirect(service!);
        }

        await auditTrail.RecordAsync(archived!.ToArchivedAuditRecord(model.Reason.Trim()), cancellationToken);
        TempData.SetSuccess($"Servicen {ServicesViewModelMapper.Summary(archived!)} er arkiveret. Nøgler og historik er bevaret, og den kan gendannes.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [RequireRecentAuthentication(ReturnAction = nameof(Details), KeepId = true)]
    public async Task<IActionResult> Restore(Guid id, CancellationToken cancellationToken)
    {
        var (service, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        var (result, restored) = await serviceManager.RestoreAsync(id, cancellationToken);
        var summary = ServicesViewModelMapper.Summary(service!);
        switch (result)
        {
            case SaveServiceResult.NotFound:
                return NotFound();
            case SaveServiceResult.DuplicateName:
                TempData.SetError($"{summary} kan ikke gendannes, fordi en anden service i miljøet har samme navn. Omdøb eller arkivér den først.");
                return RedirectToAction(nameof(Details), new { id });
            case SaveServiceResult.DuplicateKeyController:
                TempData.SetError($"{summary} kan ikke gendannes, fordi en anden service i miljøet bruger samme KeyController-URL.");
                return RedirectToAction(nameof(Details), new { id });
            case not SaveServiceResult.Success:
                TempData.SetError($"{summary} er ikke arkiveret.");
                return RedirectToAction(nameof(Details), new { id });
        }

        await auditTrail.RecordAsync(service!.ToStatusAuditRecord(restored!, AuditActions.ServiceRestored), cancellationToken);
        TempData.SetSuccess($"Servicen {summary} er gendannet som {restored!.Status.GetDisplayName().ToLowerInvariant()}.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [RequireRecentAuthentication(ReturnAction = nameof(Details), KeepId = true)]
    public Task<IActionResult> Pause(Guid id, CancellationToken cancellationToken) =>
        ChangeStatusAsync(id, serviceManager.PauseAsync, AuditActions.ServicePaused,
            "er pauset. Den overvåges og synkroniseres ikke, før den genoptages.", "kan kun pauses, når den er aktiv.", cancellationToken);

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [RequireRecentAuthentication(ReturnAction = nameof(Details), KeepId = true)]
    public Task<IActionResult> Resume(Guid id, CancellationToken cancellationToken) =>
        ChangeStatusAsync(id, serviceManager.ResumeAsync, AuditActions.ServiceResumed,
            "er genoptaget og aktiv igen.", "kan kun genoptages, når den er pauset og har været aktiv.", cancellationToken);

    private async Task<IActionResult> ChangeStatusAsync(
        Guid id,
        Func<Guid, CancellationToken, Task<(SaveServiceResult Result, ServiceDto? Service)>> change,
        string action,
        string successText,
        string invalidText,
        CancellationToken cancellationToken)
    {
        var (service, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        var (result, changed) = await change(id, cancellationToken);
        var summary = ServicesViewModelMapper.Summary(service!);
        switch (result)
        {
            case SaveServiceResult.NotFound:
                return NotFound();
            case not SaveServiceResult.Success:
                TempData.SetError($"{summary} {invalidText}");
                return RedirectToAction(nameof(Details), new { id });
        }

        await auditTrail.RecordAsync(service!.ToStatusAuditRecord(changed!, action), cancellationToken);
        TempData.SetSuccess($"Servicen {summary} {successText}");
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>Henter servicen og kontrollerer adgangen til den (resource-based). 404, hvis den ikke findes, og "Ingen adgang" uden scope.</summary>
    private async Task<(ServiceDto? Service, IActionResult? Denied)> GetAuthorizedAsync(Guid id, CancellationToken cancellationToken)
    {
        var service = await serviceManager.GetByIdAsync(id, cancellationToken);
        if (service is null)
        {
            return (null, NotFound());
        }

        var authorization = await authorizationService.AuthorizeAsync(
            User, new ServiceResource(service.Id, service.Environment), AuthorizationPolicies.ServiceAccess);
        return authorization.Succeeded ? (service, null) : (null, Forbid());
    }

    private async Task<bool> CanManageAsync() =>
        (await authorizationService.AuthorizeAsync(User, AuthorizationPolicies.AdminOnly)).Succeeded;

    private async Task<bool> CanManageKeysAsync() =>
        (await authorizationService.AuthorizeAsync(User, AuthorizationPolicies.KeyManagement)).Succeeded;

    private IActionResult ArchivedRedirect(ServiceDto service)
    {
        TempData.SetError($"{ServicesViewModelMapper.Summary(service)} er arkiveret og kan ikke ændres. Gendan den først.");
        return RedirectToAction(nameof(Details), new { id = service.Id });
    }

    /// <summary>Registrér-formularen igen. Nøglerne sendes aldrig tilbage til browseren og skal skrives igen.</summary>
    private ViewResult RegisterView(RegisterServicesViewModel model)
    {
        model.MasterKey = string.Empty;
        model.MonitorKey = null;
        return View(nameof(Register), model);
    }

    /// <summary>
    /// Udfylder URL'erne ud fra projekttype og base-URL uden at gemme (uden JavaScript). Kun projekttype og base-URL valideres,
    /// så en halvt udfyldt formular ikke viser fejl. Nøglerne skal skrives igen.
    /// </summary>
    private ViewResult FillUrls(ServiceFormViewModel model)
    {
        ModelState.Clear();
        var baseUrlError = string.IsNullOrWhiteSpace(model.BaseUrl)
            ? "Skriv base-URL'en, fx https://service.example.com."
            : OutboundUrl.Validate(model.BaseUrl, out _);
        if (model.ProjectType is null)
        {
            ModelState.AddModelError(nameof(model.ProjectType), "Vælg en projekttype først.");
        }
        else if (ServiceUrlTemplates.Paths(model.ProjectType.Value) is null)
        {
            ModelState.AddModelError(nameof(model.ProjectType), "Projekttypen Andet har ingen standardruter. Skriv URL'erne i hånden.");
        }
        if (baseUrlError is not null)
        {
            ModelState.AddModelError(nameof(model.BaseUrl), baseUrlError);
        }

        if (ModelState.IsValid)
        {
            model.UrlsFilled = model.FillUrls();
        }

        if (model is RegisterServicesViewModel register)
        {
            register.MasterKey = string.Empty;
            register.MonitorKey = null;
            return View(nameof(Register), register);
        }

        return View(nameof(Edit), model);
    }

    private void AddSaveError(SaveServiceResult result)
    {
        switch (result)
        {
            case SaveServiceResult.DuplicateName:
                ModelState.AddModelError(nameof(ServiceFormViewModel.Name), "Der findes allerede en service med det navn i miljøet.");
                break;
            case SaveServiceResult.DuplicateKeyController:
                ModelState.AddModelError(nameof(ServiceFormViewModel.KeyControllerUrl), "En anden service i miljøet bruger allerede den KeyController-URL.");
                break;
            case SaveServiceResult.ConcurrencyConflict:
                ModelState.AddModelError(string.Empty, "Servicen er ændret af en anden, siden du åbnede siden. Åbn siden igen, og gentag din ændring.");
                break;
            default:
                ModelState.AddModelError(string.Empty, "Servicen kunne ikke gemmes.");
                break;
        }
    }
}
