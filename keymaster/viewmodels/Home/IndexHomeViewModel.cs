using keymaster.Data.Models;
using keymaster.ViewModels.ApiKeys;

namespace keymaster.ViewModels.Home;

/// <summary>Dashboardet: filtrene og den del, der opdateres automatisk.</summary>
public class IndexHomeViewModel
{
    public ServiceEnvironment? Environment { get; set; }
    public string? Group { get; set; }

    /// <summary>Udløbsvinduet i dage (7, 14, 30, 60 eller 90).</summary>
    public int Window { get; set; }

    /// <summary>Grafernes periode: 24h, 7d eller 30d.</summary>
    public string Period { get; set; } = HomeViewModelMapper.DefaultPeriod;

    public List<OptionViewModel> EnvironmentOptions { get; set; } = [];
    public List<OptionViewModel> GroupOptions { get; set; } = [];
    public List<OptionViewModel> WindowOptions { get; set; } = [];
    public List<OptionViewModel> PeriodOptions { get; set; } = [];

    public bool HasFilter { get; set; }

    /// <summary>Administratorer ser knappen Registrér service.</summary>
    public bool CanRegister { get; set; }

    public DashboardHomeViewModel Dashboard { get; set; } = new();
}
