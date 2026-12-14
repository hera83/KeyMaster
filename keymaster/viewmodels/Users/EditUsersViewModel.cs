using System.ComponentModel.DataAnnotations;
using keymaster.Data.Models;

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

    [Required(ErrorMessage = "Vælg en rolle.")]
    [EnumDataType(typeof(UserRole), ErrorMessage = "Vælg en rolle.")]
    [Display(Name = "Rolle")]
    public UserRole Role { get; set; }

    [Display(Name = "Aktiv")]
    public bool IsActive { get; set; }

    /// <summary>Den indloggede brugers egen konto: rollen og aktiv-status kan ikke ændres. Fyldes i controlleren.</summary>
    public bool IsCurrentUser { get; set; }

    /// <summary>Totrinsbekræftelse (kun til visning og knappen Nulstil). Fyldes i controlleren.</summary>
    public bool TwoFactorEnabled { get; set; }

    public DateTime? TwoFactorEnabledAt { get; set; }
}
