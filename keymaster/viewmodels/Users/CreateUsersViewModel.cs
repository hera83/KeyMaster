using System.ComponentModel.DataAnnotations;
using keymaster.Data.Models;

namespace keymaster.ViewModels.Users;

public class CreateUsersViewModel
{
    [Required(ErrorMessage = "Skriv et brugernavn.")]
    [StringLength(100, ErrorMessage = "Brugernavnet må højst være {1} tegn.")]
    [Display(Name = "Brugernavn")]
    public string UserName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Skriv et visningsnavn.")]
    [StringLength(200, ErrorMessage = "Visningsnavnet må højst være {1} tegn.")]
    [Display(Name = "Visningsnavn")]
    public string DisplayName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Skriv en adgangskode.")]
    [StringLength(200, MinimumLength = 12, ErrorMessage = "Adgangskoden skal være mindst {2} tegn.")]
    [DataType(DataType.Password)]
    [Display(Name = "Adgangskode")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vælg en rolle.")]
    [EnumDataType(typeof(UserRole), ErrorMessage = "Vælg en rolle.")]
    [Display(Name = "Rolle")]
    public UserRole Role { get; set; } = UserRole.ReadOnly;
}
