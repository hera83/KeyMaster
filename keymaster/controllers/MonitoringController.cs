using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Authentication;
using keymaster.Infrastructure.Time;
using keymaster.Managers.Incidents.Interfaces;
using keymaster.Managers.Keys.Interfaces;
using keymaster.Managers.Mcp.Dtos;
using keymaster.Managers.Mcp.Interfaces;
using keymaster.Managers.Monitoring.Dtos;
using keymaster.Managers.Monitoring.Interfaces;
using keymaster.ViewModels.Monitoring;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace keymaster.Controllers;

/// <summary>
/// Overvågningen af services: siden Overvågning, servicens faner REST API, MCP og Overvågning, Kør test nu og
/// Kontrolindstillinger. Visning kræver login og adgang til servicen. Kør test nu og Kontrolindstillinger kræver
/// Administrator eller Drift (Operations) og adgang til servicen. Godkendelse og fjernelse af MCP-tool-tests kræver
/// Administrator, adgang til servicen og genbekræftelse. Managerne skriver handlingerne i revisionsloggen. Efter Kør test nu
/// vurderes alarmerne med det samme.
/// </summary>
public class MonitoringController(
    IMonitoringManager monitoringManager,
    IMcpManager mcpManager,
    IIncidentManager incidentManager,
    IKeyManager keyManager,
    ServiceAccess serviceAccess,
    IAuthorizationService authorizationService,
    DisplayTimeZone displayTimeZone) : Controller
{
    public const int PageSize = 50;

    [HttpGet]
    public async Task<IActionResult> Index(
        string? q, ServiceEnvironment? environment, MonitorStatus? status, CancellationToken cancellationToken, int page = 1)
    {
        var access = await serviceAccess.GetAsync(User, cancellationToken);
        var query = MonitoringViewModelMapper.ToOverviewQueryDto(q, environment, status, page, PageSize, access);
        var overview = await monitoringManager.GetOverviewAsync(query, cancellationToken);
        var hasAnyAccess = access.AllServices || access.Environments.Count > 0 || access.ServiceIds.Count > 0;
        return View(overview.ToIndexMonitoringViewModel(query, hasAnyAccess, displayTimeZone));
    }

    /// <summary>Servicens side, fanen Overvågning.</summary>
    [HttpGet]
    public async Task<IActionResult> Service(Guid id, CancellationToken cancellationToken)
    {
        var (monitoring, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        return View(monitoring!.ToServiceMonitoringViewModel(await CanOperateAsync(), displayTimeZone));
    }

    /// <summary>Servicens side, fanen REST API.</summary>
    [HttpGet]
    public async Task<IActionResult> Rest(Guid id, CancellationToken cancellationToken)
    {
        var (monitoring, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        var monitorKey = await keyManager.GetMonitorKeyAsync(id, cancellationToken);
        return View(monitoring!.ToRestMonitoringViewModel(
            await CanOperateAsync(), await IsAdministratorAsync(), monitorKey, Url.Action(nameof(Rest), new { id })));
    }

    /// <summary>Servicens side, fanen MCP: status, diagnostik, katalog og tool-tests.</summary>
    [HttpGet]
    public async Task<IActionResult> Mcp(Guid id, CancellationToken cancellationToken)
    {
        var (monitoring, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        var catalog = await mcpManager.GetCatalogAsync(id, cancellationToken);
        if (catalog is null)
        {
            return NotFound();
        }

        var monitorKey = await keyManager.GetMonitorKeyAsync(id, cancellationToken);
        return View(monitoring!.ToMcpMonitoringViewModel(
            catalog, await CanOperateAsync(), await IsAdministratorAsync(), monitorKey, Url.Action(nameof(Mcp), new { id })));
    }

    /// <summary>Inspicér MCP-tool: metadata og skemaer fra det seneste katalog og formularen til tool-testen.</summary>
    [HttpGet]
    public async Task<IActionResult> McpTool(Guid id, string? name, CancellationToken cancellationToken)
    {
        var (monitoring, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        var details = string.IsNullOrEmpty(name) ? null : await mcpManager.GetToolAsync(id, name, cancellationToken);
        return details is null
            ? NotFound()
            : View(details.ToMcpToolMonitoringViewModel(monitoring!.Service, name!, await IsAdministratorAsync()));
    }

    /// <summary>Katalogændringer: tilføjede og fjernede tools, prompts og resources og ændrede skemaer.</summary>
    [HttpGet]
    public async Task<IActionResult> McpChanges(Guid id, CancellationToken cancellationToken)
    {
        var (monitoring, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        var changes = await mcpManager.GetChangesAsync(id, cancellationToken);
        return View(changes.ToMcpChangesMonitoringViewModel(monitoring!.Service));
    }

    /// <summary>Godkend som tool-test: kun read-only tools, som ikke er destruktive i det seneste katalog.</summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [RequireRecentAuthentication(ReturnAction = nameof(Mcp), KeepId = true)]
    public async Task<IActionResult> ApproveToolTest(Guid id, [Bind(Prefix = "Form")] ApproveToolTestFormViewModel form, CancellationToken cancellationToken)
    {
        var (monitoring, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        if (ModelState.IsValid)
        {
            var result = await mcpManager.ApproveToolTestAsync(id, form.ToApproveToolTestDto(User.Identity?.Name ?? string.Empty), cancellationToken);
            if (result.Result == ToolTestResult.Success)
            {
                TempData.SetSuccess($"{form.ToolName} er godkendt som tool-test. Den kører med MCP-tool-testen.");
                return RedirectToAction(nameof(McpTool), new { id, name = form.ToolName });
            }

            if (result.Result == ToolTestResult.NotFound && string.IsNullOrEmpty(form.ToolName))
            {
                return NotFound();
            }

            ModelState.AddModelError(result.Result == ToolTestResult.Invalid ? "Form.ArgumentsJson" : string.Empty, result.ToToolTestMessage());
        }

        var details = await mcpManager.GetToolAsync(id, form.ToolName, cancellationToken);
        return details is null
            ? NotFound()
            : View(nameof(McpTool), details.ToMcpToolMonitoringViewModel(monitoring!.Service, form.ToolName, isAdministrator: true, form));
    }

    /// <summary>Fjern tool-test: overvågningen kalder ikke længere tool'et.</summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [RequireRecentAuthentication(ReturnAction = nameof(Mcp), KeepId = true)]
    public async Task<IActionResult> RemoveToolTest(Guid id, [FromForm] string? name, CancellationToken cancellationToken)
    {
        var (_, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        if (string.IsNullOrEmpty(name) || await mcpManager.RemoveToolTestAsync(id, name, cancellationToken) == ToolTestResult.NotFound)
        {
            return NotFound();
        }

        TempData.SetSuccess($"Tool-testen for {name} er fjernet. Overvågningen kalder ikke længere tool'et.");
        return RedirectToAction(nameof(Mcp), new { id });
    }

    /// <summary>
    /// Kør test nu: kører servicens kontroller med det samme. scope "mcp" (Kør MCP-test) kører kun MCP-kontrollerne.
    /// returnUrl sender tilbage til en lokal side (fx fanen REST API eller MCP).
    /// </summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.Operations)]
    public async Task<IActionResult> Run(Guid id, [FromForm] string? returnUrl, [FromForm] string? scope, CancellationToken cancellationToken)
    {
        var (_, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        var result = await monitoringManager.RunNowAsync(id, MonitoringViewModelMapper.ToRunKinds(scope), cancellationToken);
        if (result.Result == RunChecksResult.NotFound)
        {
            return NotFound();
        }

        // Alarmerne vurderes med det samme, så Alarmer passer til målingerne. Kører en evaluering allerede, gør den det.
        await incidentManager.EvaluateAsync(cancellationToken);

        var (success, message) = MonitoringViewModelMapper.ToRunMessage(result);
        if (success)
        {
            TempData.SetSuccess(message);
        }
        else
        {
            TempData.SetError(message);
        }

        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Service), new { id });
    }

    /// <summary>Kontrolindstillinger for servicens kontroller. kind vælger den kontrol, formularen viser.</summary>
    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.Operations)]
    public async Task<IActionResult> Settings(Guid id, MonitorCheckKind? kind, CancellationToken cancellationToken)
    {
        var (monitoring, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        return View(monitoring!.ToSettingsMonitoringViewModel(kind ?? MonitorCheckKind.KeyController));
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.Operations)]
    public async Task<IActionResult> Settings(
        Guid id, [Bind(Prefix = "Form")] CheckSettingsFormViewModel form, CancellationToken cancellationToken)
    {
        var (monitoring, denied) = await GetAuthorizedAsync(id, cancellationToken);
        if (denied is not null)
        {
            return denied;
        }

        var kind = form.Kind is { } selected && Enum.IsDefined(selected) ? selected : MonitorCheckKind.KeyController;
        if (!ModelState.IsValid)
        {
            return View(monitoring!.ToSettingsMonitoringViewModel(kind, form));
        }

        var result = await monitoringManager.UpdateCheckSettingsAsync(id, kind, form.ToMonitorCheckSettingsDto(), cancellationToken);
        switch (result.Result)
        {
            case UpdateCheckSettingsResult.NotFound:
                return NotFound();
            case UpdateCheckSettingsResult.Invalid:
                foreach (var (field, message) in result.Errors)
                {
                    ModelState.AddModelError($"Form.{field}", message);
                }

                return View(monitoring!.ToSettingsMonitoringViewModel(kind, form));
            case UpdateCheckSettingsResult.Unchanged:
                TempData.SetSuccess($"{kind.GetDisplayName()}: ingen ændringer.");
                break;
            default:
                TempData.SetSuccess($"{kind.GetDisplayName()}: indstillingerne er gemt. Kontrollen kører inden for et minut.");
                break;
        }

        return RedirectToAction(nameof(Settings), new { id, kind });
    }

    private async Task<(ServiceMonitoringDto? Monitoring, IActionResult? Denied)> GetAuthorizedAsync(Guid id, CancellationToken cancellationToken)
    {
        var monitoring = await monitoringManager.GetServiceMonitoringAsync(id, cancellationToken);
        if (monitoring is null)
        {
            return (null, NotFound());
        }

        var service = monitoring.Service;
        var access = await authorizationService.AuthorizeAsync(
            User, new ServiceResource(service.Id, service.Environment), AuthorizationPolicies.ServiceAccess);
        return access.Succeeded ? (monitoring, null) : (null, Forbid());
    }

    private async Task<bool> CanOperateAsync() =>
        (await authorizationService.AuthorizeAsync(User, AuthorizationPolicies.Operations)).Succeeded;

    private async Task<bool> IsAdministratorAsync() =>
        (await authorizationService.AuthorizeAsync(User, AuthorizationPolicies.AdminOnly)).Succeeded;
}
