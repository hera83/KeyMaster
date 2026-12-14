using keymaster.Managers.Dashboard.Dtos;

namespace keymaster.Managers.Dashboard.Interfaces;

public interface IDashboardManager
{
    /// <summary>Dashboardet inden for brugerens adgang og filtrene. Alle tal tæller kun services, brugeren har adgang til.</summary>
    Task<DashboardDto> GetAsync(DashboardQueryDto query, CancellationToken cancellationToken = default);

    /// <summary>
    /// Den globale søgning i services, nøgler, forbrugere og hændelser. Services, nøgler og hændelser kun inden for brugerens
    /// adgang (som deres lister). Tekst under 2 tegn giver intet resultat.
    /// </summary>
    Task<GlobalSearchResultDto> SearchAsync(GlobalSearchDto search, CancellationToken cancellationToken = default);
}
