using System.Linq.Expressions;
using keymaster.Data.Models;
using keymaster.Repositories.Users.Dtos;

namespace keymaster.Repositories.Users.Mappers;

public static class UserMapper
{
    public static readonly Expression<Func<User, UserDto>> ToDtoExpression = x => new UserDto
    {
        Id = x.Id,
        UserName = x.UserName,
        DisplayName = x.DisplayName,
        SecurityStamp = x.SecurityStamp,
        Role = x.Role,
        IsActive = x.IsActive,
        LastLoginAt = x.LastLoginAt,
        CreatedAt = x.CreatedAt,
        TwoFactorEnabled = x.TotpSecretId != null,
        TwoFactorEnabledAt = x.TwoFactorEnabledAt
    };

    public static readonly Expression<Func<User, UserTwoFactorDto>> ToTwoFactorDtoExpression = x => new UserTwoFactorDto
    {
        UserId = x.Id,
        TotpSecretId = x.TotpSecretId,
        PendingTotpSecretId = x.PendingTotpSecretId,
        TwoFactorEnabledAt = x.TwoFactorEnabledAt
    };

    private static readonly Func<User, UserDto> CompiledToDto = ToDtoExpression.Compile();

    public static UserDto ToDto(this User entity) => CompiledToDto(entity);

    public static User ToEntity(this CreateUserDto dto) => new()
    {
        // PasswordHash sættes af repositoriet, som ejer hashingen.
        UserName = dto.UserName.Trim(),
        DisplayName = dto.DisplayName.Trim(),
        Role = dto.Role,
        IsActive = true
    };

    public static UserRecoveryCode ToRecoveryCode(this string codeHash, Guid userId) => new()
    {
        UserId = userId,
        CodeHash = codeHash
    };

    public static void ApplyTo(this UpdateUserDto dto, User entity)
    {
        entity.DisplayName = dto.DisplayName.Trim();

        // Ny stamp, når rettigheder eller aktiv-status ændres, så ændringen slår igennem med det samme.
        if (entity.Role != dto.Role || entity.IsActive != dto.IsActive)
        {
            entity.Role = dto.Role;
            entity.IsActive = dto.IsActive;
            entity.SecurityStamp = Guid.NewGuid();
        }
    }
}
