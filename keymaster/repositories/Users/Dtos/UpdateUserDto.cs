using keymaster.Data.Models;

namespace keymaster.Repositories.Users.Dtos;

public class UpdateUserDto
{
    public string DisplayName { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.ReadOnly;
    public bool IsActive { get; set; }
}
