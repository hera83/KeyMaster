using System.ComponentModel.DataAnnotations;
using keymaster.Managers.Incidents;

namespace keymaster.ViewModels.Alarms;

/// <summary>Formularen Driftskommentar.</summary>
public class CommentAlarmsViewModel
{
    [Required(ErrorMessage = "Skriv en kommentar.")]
    [StringLength(IncidentManager.CommentMaxLength, ErrorMessage = "Kommentaren må højst være {1} tegn.")]
    [Display(Name = "Driftskommentar")]
    public string Text { get; set; } = string.Empty;
}
