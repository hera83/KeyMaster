using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>Et berørt endpoints tilstand i en hændelse. Gemmes som tekst.</summary>
public enum IncidentEndpointState
{
    [Display(Name = "Fejler")]
    Failing,

    [Display(Name = "Rask")]
    Recovered,

    [Display(Name = "Ikke længere overvåget")]
    NotMonitored
}
