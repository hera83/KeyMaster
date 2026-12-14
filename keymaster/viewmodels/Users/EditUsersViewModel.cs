using System.ComponentModel.DataAnnotations;

namespace keymaster.ViewModels.Users;

public class EditUsersViewModel
{
    public Guid Id { get; set; }

    [Display(Name = "Brugernavn")]
    public string UserName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Skriv et visningsnavn.")]
    [StringLength(200, ErrorMessage = "Visningsnavnet må højst være {1} tegn.")]
    [Display(Name = "Visningsnavn")]
    public string DisplayName { get; set; } = string.Empty;

    [Display(Name = "Administrator")]
    public bool IsAdmin { get; set; }

    [Display(Name = "Aktiv")]
    public bool IsActive { get; set; }
}
