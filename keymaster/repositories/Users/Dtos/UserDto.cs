using keymaster.Data.Models;

namespace keymaster.Repositories.Users.Dtos;

public class UserDto
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public Guid SecurityStamp { get; set; }
    public UserRole Role { get; set; } = UserRole.ReadOnly;
    public bool IsActive { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; }

    /// <summary>Har brugeren slået totrinsbekræftelse til (en bekræftet TOTP-hemmelighed)?</summary>
    public bool TwoFactorEnabled { get; set; }

    public DateTime? TwoFactorEnabledAt { get; set; }
}
