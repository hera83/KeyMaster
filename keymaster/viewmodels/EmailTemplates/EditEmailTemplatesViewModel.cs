using System.ComponentModel.DataAnnotations;
using keymaster.Data.Configurations;

namespace keymaster.ViewModels.EmailTemplates;

/// <summary>Redigér en skabelon. Knappen Forhåndsvis viser resultatet med eksempeldata uden at gemme.</summary>
public class EditEmailTemplatesViewModel
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Skriv et emne.")]
    [StringLength(EmailTemplateConfiguration.SubjectLength, ErrorMessage = "Emnet må højst være {1} tegn.")]
    [Display(Name = "Emne")]
    public string Subject { get; set; } = string.Empty;

    [Required(ErrorMessage = "Skriv indholdet.")]
    [StringLength(EmailTemplateConfiguration.BodyLength, ErrorMessage = "Indholdet må højst være {1} tegn.")]
    [Display(Name = "Indhold")]
    public string Body { get; set; } = string.Empty;

    public Guid ConcurrencyStamp { get; set; }

    // Kun til visning. Fyldes af controlleren, også når formularen vises igen.
    public string TypeText { get; set; } = string.Empty;
    public int Version { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<EmailTemplateVariableViewModel> Variables { get; set; } = [];
    public string? PreviewSubject { get; set; }
    public string? PreviewText { get; set; }
}
