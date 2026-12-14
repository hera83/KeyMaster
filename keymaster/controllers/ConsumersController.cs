using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Audit;
using keymaster.Infrastructure.Authentication;
using keymaster.Infrastructure.TagHelpers;
using keymaster.Infrastructure.Time;
using keymaster.Managers.Keys.Interfaces;
using keymaster.Repositories.Consumers.Dtos;
using keymaster.ViewModels.ApiKeys;
using keymaster.ViewModels.Consumers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace keymaster.Controllers;

/// <summary>
/// Forbrugere: systemer og personer, der bruger nøglerne. Alle, der er logget ind, kan se dem. Antal og nøgler vises kun for
/// services, brugeren har adgang til. Tilføj, ret og slet kræver Administrator eller API-administrator (KeyManagement).
/// Sletning beholder nøglerne uden forbruger. Alle ændringer skrives i revisionsloggen.
/// </summary>
public class ConsumersController(
    IKeyManager keyManager,
    ServiceAccess serviceAccess,
    IAuthorizationService authorizationService,
    IAuditTrail auditTrail,
    DisplayTimeZone displayTimeZone,
    TimeProvider timeProvider) : Controller
{
    /// <summary>Nøgler på forbrugerens side (én side, samme grænse som listen over nøgler).</summary>
    public const int KeysPageSize = 500;

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var access = await serviceAccess.GetAsync(User, cancellationToken);
        var items = await keyManager.SearchConsumersAsync(access, cancellationToken);
        return View(items.ToIndexConsumersViewModel(await CanManageAsync()));
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var consumer = await keyManager.GetConsumerAsync(id, cancellationToken);
        if (consumer is null)
        {
            return NotFound();
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var access = await serviceAccess.GetAsync(User, cancellationToken);
        var search = ApiKeysViewModelMapper.ToSearchRemoteKeysDto(null, null, id, null, 1, KeysPageSize, access, now);
        var keys = await keyManager.SearchAsync(search, cancellationToken);
        return View(consumer.ToDetailsConsumersViewModel(keys, await CanManageAsync(), displayTimeZone, now));
    }

    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.KeyManagement)]
    public IActionResult Create() => View(new CreateConsumersViewModel());

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.KeyManagement)]
    public async Task<IActionResult> Create(CreateConsumersViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var (result, consumer) = await keyManager.CreateConsumerAsync(model.ToSaveConsumerDto(), cancellationToken);
        if (result == SaveConsumerResult.DuplicateName)
        {
            ModelState.AddModelError(nameof(model.Name), "Der findes allerede en forbruger med det navn.");
            return View(model);
        }

        await auditTrail.RecordAsync(consumer!.ToCreatedAuditRecord(), cancellationToken);
        TempData.SetSuccess($"Forbrugeren {consumer!.Name} er tilføjet.");
        return RedirectToAction(nameof(Details), new { id = consumer.Id });
    }

    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.KeyManagement)]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var consumer = await keyManager.GetConsumerAsync(id, cancellationToken);
        return consumer is null ? NotFound() : View(consumer.ToEditConsumersViewModel());
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.KeyManagement)]
    public async Task<IActionResult> Edit(Guid id, EditConsumersViewModel model, CancellationToken cancellationToken)
    {
        var before = await keyManager.GetConsumerAsync(id, cancellationToken);
        if (before is null)
        {
            return NotFound();
        }
        if (!ModelState.IsValid)
        {
            model.Id = id;
            return View(model);
        }

        var (result, after) = await keyManager.UpdateConsumerAsync(id, model.ToSaveConsumerDto(), cancellationToken);
        switch (result)
        {
            case SaveConsumerResult.NotFound:
                return NotFound();
            case SaveConsumerResult.DuplicateName:
                model.Id = id;
                ModelState.AddModelError(nameof(model.Name), "Der findes allerede en forbruger med det navn.");
                return View(model);
        }

        await auditTrail.RecordAsync(before.ToUpdatedAuditRecord(after!), cancellationToken);
        TempData.SetSuccess($"Forbrugeren {after!.Name} er gemt.");
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>Sletter forbrugeren. Bekræftelsesdialogen (km-confirm) sender navnet som ConfirmValue, og det kontrolleres her.</summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.KeyManagement)]
    public async Task<IActionResult> Delete(
        Guid id, [FromForm(Name = ConfirmTagHelper.ConfirmValueField)] string? confirmValue, CancellationToken cancellationToken)
    {
        var consumer = await keyManager.GetConsumerAsync(id, cancellationToken);
        if (consumer is null)
        {
            return NotFound();
        }

        if (!string.Equals(confirmValue?.Trim(), consumer.Name, StringComparison.OrdinalIgnoreCase))
        {
            await auditTrail.RecordAsync(consumer.ToDeletedAuditRecord(AuditResult.Failure, "Navnet blev ikke bekræftet."), cancellationToken);
            TempData.SetError($"Forbrugeren {consumer.Name} blev ikke slettet, fordi navnet ikke blev skrevet korrekt.");
            return RedirectToAction(nameof(Details), new { id });
        }

        if (!await keyManager.DeleteConsumerAsync(id, cancellationToken))
        {
            return NotFound();
        }

        await auditTrail.RecordAsync(consumer.ToDeletedAuditRecord(AuditResult.Success), cancellationToken);
        TempData.SetSuccess($"Forbrugeren {consumer.Name} er slettet. Nøglerne er bevaret uden forbruger.");
        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> CanManageAsync() =>
        (await authorizationService.AuthorizeAsync(User, AuthorizationPolicies.KeyManagement)).Succeeded;
}
