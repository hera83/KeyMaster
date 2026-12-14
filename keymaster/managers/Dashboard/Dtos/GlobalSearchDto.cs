using keymaster.Repositories.Services.Dtos;

namespace keymaster.Managers.Dashboard.Dtos;

/// <summary>Den globale søgning: tekst og brugerens adgang.</summary>
public class GlobalSearchDto
{
    public string Text { get; set; } = string.Empty;
    public ServiceAccessDto Access { get; set; } = new();

    /// <summary>Højst så mange resultater pr. gruppe.</summary>
    public int Limit { get; set; } = DashboardManager.SearchLimit;
}
