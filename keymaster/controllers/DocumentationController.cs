using System.Text;
using keymaster.Extensions;
using keymaster.Infrastructure.Authentication;
using keymaster.Managers.Documentation.Interfaces;
using keymaster.Repositories.Services.Dtos;
using keymaster.ViewModels.Documentation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace keymaster.Controllers;

/// <summary>
/// Dokumentation: OpenAPI, MCP-katalog og KeyController-kontrakt pr. service, kun for services med adgang. Hent igen kræver
/// KeyManagement og adgang til servicen. Alt fra servicen vises som tekst. Manageren skriver hentningen i revisionsloggen.
/// </summary>
public class DocumentationController(
    IDocumentationManager documentationManager,
    ServiceAccess serviceAccess,
    IAuthorizationService authorizationService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var access = await serviceAccess.GetAsync(User, cancellationToken);
        var services = await documentationManager.GetOverviewAsync(access, cancellationToken);
        var hasAnyAccess = access.AllServices || access.Environments.Count > 0 || access.ServiceIds.Count > 0;
        return View(services.ToIndexDocumentationViewModel(hasAnyAccess));
    }

    [HttpGet]
    public async Task<IActionResult> OpenApi(Guid id, CancellationToken cancellationToken)
    {
        var dto = await documentationManager.GetOpenApiAsync(id, cancellationToken);
        if (dto is null)
        {
            return NotFound();
        }

        if (!await CanAccessAsync(dto.Service))
        {
            return Forbid();
        }

        var canRefresh = (await authorizationService.AuthorizeAsync(User, AuthorizationPolicies.KeyManagement)).Succeeded;
        var canEdit = (await authorizationService.AuthorizeAsync(User, AuthorizationPolicies.AdminOnly)).Succeeded;
        return View(dto.ToOpenApiDocumentationViewModel(canRefresh, canEdit));
    }

    /// <summary>Det gemte dokument (redigeret) som fil. Sendes som download, så browseren aldrig viser det som en side.</summary>
    [HttpGet]
    public async Task<IActionResult> OpenApiJson(Guid id, CancellationToken cancellationToken)
    {
        var dto = await documentationManager.GetOpenApiAsync(id, cancellationToken);
        if (dto is null)
        {
            return NotFound();
        }

        if (!await CanAccessAsync(dto.Service))
        {
            return Forbid();
        }

        if (dto.Document?.Content is not { } content)
        {
            return NotFound();
        }

        Response.Headers.CacheControl = "no-store";
        return File(Encoding.UTF8.GetBytes(content), "application/json", dto.ToJsonFileName());
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.KeyManagement)]
    public async Task<IActionResult> Refresh(Guid id, CancellationToken cancellationToken)
    {
        var service = await documentationManager.GetServiceAsync(id, cancellationToken);
        if (service is null)
        {
            return NotFound();
        }

        if (!await CanAccessAsync(service))
        {
            return Forbid();
        }

        var result = await documentationManager.RefreshOpenApiAsync(id, cancellationToken);
        var (success, message) = result.ToRefreshMessage();
        if (success)
        {
            TempData.SetSuccess(message);
        }
        else
        {
            TempData.SetError(message);
        }

        return RedirectToAction(nameof(OpenApi), new { id });
    }

    private async Task<bool> CanAccessAsync(ServiceDto service) =>
        (await authorizationService.AuthorizeAsync(
            User, new ServiceResource(service.Id, service.Environment), AuthorizationPolicies.ServiceAccess)).Succeeded;
}
