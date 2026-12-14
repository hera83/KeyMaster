using System.ComponentModel.DataAnnotations;
using keymaster.Data.Models;
using keymaster.ViewModels.Services;

namespace keymaster.ViewModels.AlarmRules;

/// <summary>Ny regel for et miljø eller en service (standardreglerne for alle services findes altid).</summary>
public class CreateAlarmRulesViewModel : AlarmRuleFormViewModel
{
    [Display(Name = "Gælder")]
    public AlarmScope Scope { get; set; } = AlarmScope.Service;

    [Display(Name = "Miljø")]
    public ServiceEnvironment? Environment { get; set; }

    [Display(Name = "Service")]
    public Guid? ServiceId { get; set; }

    public List<FilterOptionViewModel> EventTypeOptions { get; set; } = [];
    public List<FilterOptionViewModel> EnvironmentOptions { get; set; } = [];
    public List<FilterOptionViewModel> ServiceOptions { get; set; } = [];
}
