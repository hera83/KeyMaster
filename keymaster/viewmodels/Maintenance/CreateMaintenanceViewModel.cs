using System.ComponentModel.DataAnnotations;
using keymaster.Data.Models;
using keymaster.ViewModels.Services;

namespace keymaster.ViewModels.Maintenance;

/// <summary>Planlæg vedligeholdelse. Start og slut skrives i KeyMasters tidszone og gemmes i UTC.</summary>
public class CreateMaintenanceViewModel
{
    [Display(Name = "Gælder")]
    public AlarmScope Scope { get; set; } = AlarmScope.Service;

    [Display(Name = "Miljø")]
    public ServiceEnvironment? Environment { get; set; }

    [Display(Name = "Service")]
    public Guid? ServiceId { get; set; }

    [Required(ErrorMessage = "Skriv en årsag.")]
    [StringLength(500, ErrorMessage = "Årsagen må højst være {1} tegn.")]
    [Display(Name = "Årsag")]
    public string Reason { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vælg start.")]
    [Display(Name = "Start")]
    public DateTime? StartLocal { get; set; }

    [Required(ErrorMessage = "Vælg slut.")]
    [Display(Name = "Slut")]
    public DateTime? EndLocal { get; set; }

    /// <summary>Kun brugere med adgang til alle services kan planlægge vedligeholdelse for alle services.</summary>
    public bool CanChooseAll { get; set; }

    public string TimeZoneText { get; set; } = string.Empty;
    public List<FilterOptionViewModel> EnvironmentOptions { get; set; } = [];
    public List<FilterOptionViewModel> ServiceOptions { get; set; } = [];
}
