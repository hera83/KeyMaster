using System.ComponentModel.DataAnnotations;
using keymaster.Data.Configurations;

namespace keymaster.ViewModels.SmtpSettings;

public class TestMailSmtpSettingsViewModel
{
    [Required(ErrorMessage = "Skriv modtagerens e-mailadresse.")]
    [StringLength(NotificationJobConfiguration.RecipientLength, ErrorMessage = "Adressen må højst være {1} tegn.")]
    [Display(Name = "Modtager")]
    public string Recipient { get; set; } = string.Empty;

    // Kun til visning.
    public bool IsConfigured { get; set; }
    public string ServerText { get; set; } = string.Empty;
    public string SenderText { get; set; } = string.Empty;
}
