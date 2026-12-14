using System.ComponentModel.DataAnnotations;
using keymaster.Data.Configurations;
using keymaster.Data.Models;
using keymaster.Managers.Mail;
using keymaster.ViewModels.Services;

namespace keymaster.ViewModels.SmtpSettings;

/// <summary>
/// SMTP-indstillingerne. Adgangskoden kan kun skrives: feltet udfyldes aldrig, og en tom adgangskode beholder den gemte.
/// </summary>
public class IndexSmtpSettingsViewModel
{
    [Required(ErrorMessage = "Skriv SMTP-serverens værtsnavn.")]
    [StringLength(SmtpConfigurationConfiguration.HostLength, ErrorMessage = "Værtsnavnet må højst være {1} tegn.")]
    [Display(Name = "SMTP-server")]
    public string Host { get; set; } = string.Empty;

    [Range(1, 65535, ErrorMessage = "Porten skal være mellem {1} og {2}.")]
    [Display(Name = "Port")]
    public int Port { get; set; } = 587;

    [Display(Name = "Sikkerhed")]
    public SmtpSecurity Security { get; set; } = SmtpSecurity.StartTls;

    [StringLength(SmtpConfigurationConfiguration.AddressLength, ErrorMessage = "Brugernavnet må højst være {1} tegn.")]
    [Display(Name = "Brugernavn")]
    public string? UserName { get; set; }

    [StringLength(MailManager.MaxPasswordLength, ErrorMessage = "Adgangskoden må højst være {1} tegn.")]
    [DataType(DataType.Password)]
    [Display(Name = "Adgangskode")]
    public string? NewPassword { get; set; }

    [Display(Name = "Fjern den gemte adgangskode")]
    public bool RemovePassword { get; set; }

    [Required(ErrorMessage = "Skriv afsenderadressen.")]
    [StringLength(SmtpConfigurationConfiguration.AddressLength, ErrorMessage = "Afsenderadressen må højst være {1} tegn.")]
    [Display(Name = "Afsenderadresse")]
    public string SenderAddress { get; set; } = string.Empty;

    [StringLength(SmtpConfigurationConfiguration.NameLength, ErrorMessage = "Afsendernavnet må højst være {1} tegn.")]
    [Display(Name = "Afsendernavn")]
    public string? SenderName { get; set; }

    public Guid? ConcurrencyStamp { get; set; }

    // Kun til visning. Fyldes af controlleren, også når formularen vises igen.
    public bool HasPassword { get; set; }
    public bool IsConfigured { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public List<FilterOptionViewModel> SecurityOptions { get; set; } = [];
    public List<(string Name, string Description)> SecurityHelp { get; set; } = [];
}
