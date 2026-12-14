using System.ComponentModel.DataAnnotations;
using keymaster.Data.Models;

namespace keymaster.ViewModels.Users;

/// <summary>Adgang til services for én bruger: hele miljøer og enkelte services.</summary>
public class AccessUsersViewModel
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string RoleText { get; set; } = string.Empty;

    /// <summary>Administratorer har altid adgang til alle services, så siden kan ikke ændre noget for dem.</summary>
    public bool IsAdministrator { get; set; }

    [Display(Name = "Miljøer")]
    public List<ServiceEnvironment> SelectedEnvironments { get; set; } = [];

    [Display(Name = "Services")]
    public List<Guid> SelectedServiceIds { get; set; } = [];

    public List<AccessOptionViewModel> Environments { get; set; } = [];
    public List<AccessOptionViewModel> Services { get; set; } = [];
}
