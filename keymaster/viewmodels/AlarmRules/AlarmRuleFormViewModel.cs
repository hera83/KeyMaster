using System.ComponentModel.DataAnnotations;
using keymaster.Data.Models;
using keymaster.Managers.Alarms;
using keymaster.ViewModels.Services;

namespace keymaster.ViewModels.AlarmRules;

/// <summary>Felterne, der kan rettes på en regel (fælles for Opret og Redigér).</summary>
public class AlarmRuleFormViewModel
{
    [Display(Name = "Prioritet")]
    public AlarmPriority Priority { get; set; } = AlarmPriority.Warning;

    [Display(Name = "Reglen er slået til")]
    public bool Enabled { get; set; } = true;

    [Range(AlarmManager.MinThreshold, AlarmManager.MaxThreshold, ErrorMessage = "Fejl i træk skal være mellem {1} og {2}.")]
    [Display(Name = "Fejl i træk før hændelse")]
    public int FailureThreshold { get; set; } = 3;

    [Range(AlarmManager.MinThreshold, AlarmManager.MaxThreshold, ErrorMessage = "Raske i træk skal være mellem {1} og {2}.")]
    [Display(Name = "Vellykkede målinger i træk før raskmelding")]
    public int RecoveryThreshold { get; set; } = 2;

    [Range(AlarmManager.MinEscalateMinutes, AlarmManager.MaxEscalateMinutes, ErrorMessage = "Eskalering skal være mellem {1} og {2} minutter.")]
    [Display(Name = "Eskalér efter minutter uden kvittering")]
    public int? EscalateAfterMinutes { get; set; }

    [Range(AlarmManager.MinThresholdDays, AlarmManager.MaxThresholdDays, ErrorMessage = "Dage før udløb skal være mellem {1} og {2}.")]
    [Display(Name = "Advar dage før udløb")]
    public int? ThresholdDays { get; set; }

    [StringLength(1000, ErrorMessage = "Modtagerne må højst være {1} tegn.")]
    [Display(Name = "Modtagere")]
    public string? Recipients { get; set; }

    /// <summary>Hændelsestypen. Bruges til at vise felterne Dage og eskalering.</summary>
    public AlarmEventType EventType { get; set; }

    public List<FilterOptionViewModel> PriorityOptions { get; set; } = [];
}
