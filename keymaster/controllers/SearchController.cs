using keymaster.Infrastructure.Authentication;
using keymaster.Managers.Dashboard.Interfaces;
using keymaster.ViewModels.Search;
using Microsoft.AspNetCore.Mvc;

namespace keymaster.Controllers;

/// <summary>
/// Den globale søgning (søgefeltet i topbaren): services, API-nøgler, forbrugere og hændelser. Resultaterne er filtreret efter
/// brugerens adgang til services (ServiceAccess) i backend, præcis som listerne på de enkelte sider.
/// </summary>
public class SearchController(IDashboardManager dashboardManager, ServiceAccess serviceAccess) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? q, CancellationToken cancellationToken)
    {
        var text = SearchViewModelMapper.NormalizeQuery(q);
        if (!SearchViewModelMapper.CanSearch(text))
        {
            return View(SearchViewModelMapper.ToIndexSearchViewModel(text, null));
        }

        var access = await serviceAccess.GetAsync(User, cancellationToken);
        var result = await dashboardManager.SearchAsync(SearchViewModelMapper.ToGlobalSearchDto(text, access), cancellationToken);
        return View(SearchViewModelMapper.ToIndexSearchViewModel(text, result));
    }
}
