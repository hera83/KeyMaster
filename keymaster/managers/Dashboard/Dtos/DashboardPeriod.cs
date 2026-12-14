using System.ComponentModel.DataAnnotations;

namespace keymaster.Managers.Dashboard.Dtos;

/// <summary>Perioden i dashboardets grafer.</summary>
public enum DashboardPeriod
{
    /// <summary>De seneste 24 timer i 24 timer (timeaggregater).</summary>
    [Display(Name = "24 timer")]
    Day,

    /// <summary>De seneste 7 dage i 28 perioder á 6 timer (timeaggregater).</summary>
    [Display(Name = "7 dage")]
    Week,

    /// <summary>De seneste 30 dage i 30 døgn (døgnaggregater).</summary>
    [Display(Name = "30 dage")]
    Month
}
