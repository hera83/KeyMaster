using System.Text.Json;
using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Audit;
using keymaster.Infrastructure.Authentication;
using keymaster.Infrastructure.Outbound;
using keymaster.Infrastructure.TagHelpers;
using keymaster.Repositories.AllowedDestinations.Dtos;
using keymaster.Repositories.AllowedDestinations.Interfaces;
using keymaster.ViewModels.AllowedDestinations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace keymaster.Controllers;

/// <summary>
/// Administration → Sikkerhed → Tilladte destinationer (SSRF-beskyttelsen). Alle ændringer skrives i revisionsloggen.
/// Oprettelse, rettelse og sletning kræver et login eller en genbekræftelse inden for de sidste 15 minutter.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public class AllowedDestinationsController(
    IAllowedDestinationRepository allowedDestinationRepository,
    IAuditTrail auditTrail,
    OutboundPolicySettings outboundSettings,
    OutboundProbe outboundProbe) : Controller
{
    private const string TestResultKey = "AllowedDestinations.TestResult";
    private const string DuplicateMessage = "Der findes allerede en destination med samme vært, port og formål.";

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var destinations = await allowedDestinationRepository.GetAllAsync(cancellationToken);
        return View(destinations.ToIndexAllowedDestinationsViewModel(outboundSettings.RequireAllowlistForPublicAddresses));
    }

    [HttpGet]
    [RequireRecentAuthentication]
    public IActionResult Create() => View(new CreateAllowedDestinationsViewModel());

    [HttpPost]
    [RequireRecentAuthentication]
    public async Task<IActionResult> Create(CreateAllowedDestinationsViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var destination = await allowedDestinationRepository.CreateAsync(model.ToSaveAllowedDestinationDto(), cancellationToken);
        if (destination is null)
        {
            ModelState.AddModelError(nameof(model.Host), DuplicateMessage);
            return View(model);
        }

        await auditTrail.RecordAsync(destination.ToCreatedAuditRecord(), cancellationToken);
        TempData.SetSuccess($"Destinationen {AllowedDestinationsViewModelMapper.Summary(destination)} er tilføjet.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [RequireRecentAuthentication]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var destination = await allowedDestinationRepository.GetByIdAsync(id, cancellationToken);
        return destination is null ? NotFound() : View(destination.ToEditAllowedDestinationsViewModel());
    }

    [HttpPost]
    [RequireRecentAuthentication]
    public async Task<IActionResult> Edit(Guid id, EditAllowedDestinationsViewModel model, CancellationToken cancellationToken)
    {
        var existing = await allowedDestinationRepository.GetByIdAsync(id, cancellationToken);
        if (existing is null)
        {
            return NotFound();
        }

        model.Id = id;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var (result, updated) = await allowedDestinationRepository.UpdateAsync(id, model.ToSaveAllowedDestinationDto(), cancellationToken);
        switch (result)
        {
            case SaveAllowedDestinationResult.NotFound:
                return NotFound();
            case SaveAllowedDestinationResult.Duplicate:
                ModelState.AddModelError(nameof(model.Host), DuplicateMessage);
                return View(model);
        }

        var record = existing.ToUpdatedAuditRecord(updated!);
        if (record.Changes is not null)
        {
            await auditTrail.RecordAsync(record, cancellationToken);
        }

        TempData.SetSuccess($"Destinationen {AllowedDestinationsViewModelMapper.Summary(updated!)} er gemt.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Sletter en destination. Bekræftelsesdialogen (km-confirm) kræver en begrundelse, som gemmes i revisionsloggen.</summary>
    [HttpPost]
    [RequireRecentAuthentication(ReturnAction = nameof(Index))]
    public async Task<IActionResult> Delete(
        Guid id,
        [FromForm(Name = ConfirmTagHelper.ReasonField)] string? reason,
        CancellationToken cancellationToken)
    {
        var destination = await allowedDestinationRepository.GetByIdAsync(id, cancellationToken);
        if (destination is null)
        {
            return NotFound();
        }

        var summary = AllowedDestinationsViewModelMapper.Summary(destination);
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 3)
        {
            await auditTrail.RecordAsync(destination.ToDeletedAuditRecord(AuditResult.Failure, "Begrundelse mangler."), cancellationToken);
            TempData.SetError($"Destinationen {summary} blev ikke slettet, fordi begrundelsen mangler.");
            return RedirectToAction(nameof(Index));
        }

        if (!await allowedDestinationRepository.DeleteAsync(id, cancellationToken))
        {
            return NotFound();
        }

        await auditTrail.RecordAsync(destination.ToDeletedAuditRecord(AuditResult.Success, reason.Trim()), cancellationToken);
        TempData.SetSuccess($"Destinationen {summary} er slettet. Kald til den afvises fra nu af.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Formularen til at teste en adresse. Resultatet af seneste test kommer fra TempData (Post/Redirect/Get).</summary>
    [HttpGet]
    public IActionResult Test()
    {
        var json = TempData[TestResultKey] as string;
        var model = json is null ? null : JsonSerializer.Deserialize<TestAllowedDestinationsViewModel>(json);
        return View(model ?? new TestAllowedDestinationsViewModel());
    }

    /// <summary>Tester adressen med den udgående klient for formålet. Sender ingen nøgler og læser kun statuskoden.</summary>
    [HttpPost]
    public async Task<IActionResult> Test(TestAllowedDestinationsViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        OutboundUrl.Validate(model.Url, out var uri);
        var result = await outboundProbe.ProbeAsync(uri!, model.Purpose, cancellationToken);
        TempData[TestResultKey] = JsonSerializer.Serialize(model.ToTestAllowedDestinationsViewModel(result));
        return RedirectToAction(nameof(Test));
    }
}
