using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>Hvad en alarmregel eller et vedligeholdelsesvindue gælder for. Gemmes som tekst.</summary>
public enum AlarmScope
{
    [Display(Name = "Alle services")]
    All,

    [Display(Name = "Et miljø")]
    Environment,

    [Display(Name = "Én service")]
    Service
}
