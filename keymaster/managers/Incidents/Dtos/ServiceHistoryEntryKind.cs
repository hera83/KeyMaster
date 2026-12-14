using System.ComponentModel.DataAnnotations;

namespace keymaster.Managers.Incidents.Dtos;

/// <summary>Hvor en linje i servicens historik kommer fra.</summary>
public enum ServiceHistoryEntryKind
{
    [Display(Name = "Hændelse")]
    Incident,
    [Display(Name = "Synkronisering")]
    Sync,
    [Display(Name = "Revisionslog")]
    Audit
}
