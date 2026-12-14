using keymaster.Data.Models;
using keymaster.Repositories.Services.Dtos;

namespace keymaster.Managers.Dashboard.Dtos;

/// <summary>Det, dashboardet skal vise: brugerens adgang, filtrene og perioderne.</summary>
public class DashboardQueryDto
{
    /// <summary>De services, brugeren har adgang til. Standardværdien giver ingen services.</summary>
    public ServiceAccessDto Access { get; set; } = new();

    public ServiceEnvironment? Environment { get; set; }
    public string? Group { get; set; }

    /// <summary>Nøgler, der udløber inden for så mange dage, tæller som tæt på udløb.</summary>
    public int ExpiryWindowDays { get; set; } = DashboardManager.DefaultExpiryWindowDays;

    public DashboardPeriod Period { get; set; } = DashboardPeriod.Day;

    /// <summary>Mailkøens status (kun for brugere med policyen Operations).</summary>
    public bool IncludeMail { get; set; }
}
