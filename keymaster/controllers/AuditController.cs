using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Audit;
using keymaster.Infrastructure.Authentication;
using keymaster.Infrastructure.Time;
using keymaster.Repositories.AuditEntries.Interfaces;
using keymaster.ViewModels.Audit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace keymaster.Controllers;

/// <summary>Revisionsloggen. Kun Administrator kan se og eksportere den, og den kan ikke ændres fra brugerfladen.</summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public class AuditController(
    IAuditEntryRepository auditEntryRepository,
    IAuditTrail auditTrail,
    DisplayTimeZone displayTimeZone,
    TimeProvider timeProvider) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(
        string? text, string? kind, AuditResult? result, DateOnly? from, DateOnly? to, CancellationToken cancellationToken, int page = 1)
    {
        var search = AuditViewModelMapper.ToSearchAuditEntriesDto(text, kind, result, from, to, page, displayTimeZone);
        var entries = await auditEntryRepository.SearchAsync(search, cancellationToken);
        return View(entries.ToIndexAuditViewModel(text, kind, result, from, to));
    }

    /// <summary>
    /// Eksportér CSV med det samme filter som listen (højst 50.000 linjer, nyeste først). Kræver genbekræftelse, skrives selv i
    /// revisionsloggen og sendes med Cache-Control: no-store. En GET, fordi den kun læser: linjen i revisionsloggen registrerer adgangen.
    /// </summary>
    [HttpGet]
    [RequireRecentAuthentication]
    public async Task<IActionResult> Export(
        string? text, string? kind, AuditResult? result, DateOnly? from, DateOnly? to, CancellationToken cancellationToken)
    {
        var search = AuditViewModelMapper.ToSearchAuditEntriesDto(text, kind, result, from, to, 1, displayTimeZone);
        var entries = await auditEntryRepository.ExportAsync(search, AuditViewModelMapper.ExportMaxRows, cancellationToken);
        await auditTrail.RecordAsync(
            AuditViewModelMapper.ToExportedAuditRecord(text, kind, result, from, to, entries.Items.Count, entries.TotalCount), cancellationToken);

        Response.Headers.CacheControl = "no-store";
        return File(CsvHelper.ToUtf8WithBom(entries.ToCsv(displayTimeZone)), "text/csv; charset=utf-8",
            AuditViewModelMapper.ToExportFileName(timeProvider.GetUtcNow().UtcDateTime, displayTimeZone));
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var entry = await auditEntryRepository.GetByIdAsync(id, cancellationToken);
        return entry is null ? NotFound() : View(entry.ToDetailsAuditViewModel());
    }
}
