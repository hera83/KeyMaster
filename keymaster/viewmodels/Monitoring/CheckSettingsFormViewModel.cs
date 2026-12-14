using System.ComponentModel.DataAnnotations;
using keymaster.Data.Models;

namespace keymaster.ViewModels.Monitoring;

/// <summary>Formularen til én kontrol under Kontrolindstillinger. Grænserne kontrolleres også i MonitorDefaults.</summary>
public class CheckSettingsFormViewModel
{
    [Required(ErrorMessage = "Vælg en kontrol.")]
    [Display(Name = "Kontrol")]
    public MonitorCheckKind? Kind { get; set; }

    [Display(Name = "Overvåg med denne kontrol")]
    public bool Enabled { get; set; } = true;

    [Required(ErrorMessage = "Skriv et interval.")]
    [Range(30, 604800, ErrorMessage = "Intervallet skal være mellem {1} og {2} sekunder.")]
    [Display(Name = "Interval (sekunder)")]
    public int? IntervalSeconds { get; set; }

    [Required(ErrorMessage = "Skriv en timeout.")]
    [Range(1, 30, ErrorMessage = "Timeout skal være mellem {1} og {2} sekunder.")]
    [Display(Name = "Timeout (sekunder)")]
    public int? TimeoutSeconds { get; set; }

    [Range(100, 599, ErrorMessage = "Forventet status skal være mellem {1} og {2}.")]
    [Display(Name = "Forventet HTTP-status")]
    public int? ExpectedStatus { get; set; }

    [Range(100, 60000, ErrorMessage = "Grænsen skal være mellem {1} og {2} ms.")]
    [Display(Name = "Grænse for langsomt svar (ms)")]
    public int? DegradedThresholdMs { get; set; }

    [StringLength(500, ErrorMessage = "Stien må højst være {1} tegn.")]
    [Display(Name = "Sti til REST-testen")]
    public string? Path { get; set; }

    // Kun til visning, fyldes i controlleren.
    public string KindText { get; set; } = string.Empty;
    public string KindDescription { get; set; } = string.Empty;
    public bool UsesExpectedStatus { get; set; }
    public bool UsesThreshold { get; set; }
    public bool UsesPath { get; set; }
    public int MaxTimeoutSeconds { get; set; } = 15;
}
