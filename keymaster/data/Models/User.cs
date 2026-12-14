namespace keymaster.Data.Models;

public class User : EntityBase
{
    public string UserName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public Guid SecurityStamp { get; set; } = Guid.NewGuid();
    public UserRole Role { get; set; } = UserRole.ReadOnly;
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginAt { get; set; }
}
