using keymaster.Data.Models;
using keymaster.Infrastructure.Authentication;
using keymaster.Infrastructure.Time;
using keymaster.Repositories.AuditEntries.Interfaces;
using keymaster.ViewModels.Audit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace keymaster.Controllers;

/// <summary>Revisionsloggen. Kun Administrator kan se den, og den kan ikke ændres fra brugerfladen.</summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public class AuditController(IAuditEntryRepository auditEntryRepository, DisplayTimeZone displayTimeZone) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(
        string? text, string? kind, AuditResult? result, DateOnly? from, DateOnly? to, CancellationToken cancellationToken, int page = 1)
    {
        var search = AuditViewModelMapper.ToSearchAuditEntriesDto(text, kind, result, from, to, page, displayTimeZone);
        var entries = await auditEntryRepository.SearchAsync(search, cancellationToken);
        return View(entries.ToIndexAuditViewModel(text, kind, result, from, to));
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var entry = await auditEntryRepository.GetByIdAsync(id, cancellationToken);
        return entry is null ? NotFound() : View(entry.ToDetailsAuditViewModel());
    }
}
