namespace keymaster.ViewModels.Users;

public class IndexUsersViewModel
{
    public List<UserListItemViewModel> Users { get; set; } = [];

    /// <summary>Kræves totrin for Administrator og API-administrator (Administration → Sikkerhed)?</summary>
    public bool MfaRequiredForPrivilegedRoles { get; set; }
}
