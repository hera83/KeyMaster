using keymaster.Data.Models;

namespace keymaster.ViewModels.Users;

public class UserListItemViewModel
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public bool IsActive { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public bool IsCurrentUser { get; set; }
    public bool TwoFactorEnabled { get; set; }

    /// <summary>Kræver rollen totrinsbekræftelse (Security:RequireMfaForPrivilegedRoles)?</summary>
    public bool TwoFactorRequired { get; set; }
}
