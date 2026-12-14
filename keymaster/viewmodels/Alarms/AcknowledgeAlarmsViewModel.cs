using System.ComponentModel.DataAnnotations;
using keymaster.Managers.Incidents;

namespace keymaster.ViewModels.Alarms;

/// <summary>Formularen Kvittér med en valgfri kommentar.</summary>
public class AcknowledgeAlarmsViewModel
{
    [StringLength(IncidentManager.CommentMaxLength, ErrorMessage = "Kommentaren må højst være {1} tegn.")]
    [Display(Name = "Kommentar (valgfri)")]
    public string? Comment { get; set; }
}
