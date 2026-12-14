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
        IsAdmin = x.IsAdmin,
        IsActive = x.IsActive,
        LastLoginAt = x.LastLoginAt,
        CreatedAt = x.CreatedAt
    };

    private static readonly Func<User, UserDto> CompiledToDto = ToDtoExpression.Compile();

    public static UserDto ToDto(this User entity) => CompiledToDto(entity);

    public static User ToEntity(this CreateUserDto dto) => new()
    {
        // PasswordHash sættes af repositoriet, som ejer hashingen.
        UserName = dto.UserName.Trim(),
        DisplayName = dto.DisplayName.Trim(),
        IsAdmin = dto.IsAdmin,
        IsActive = true
    };

    public static void ApplyTo(this UpdateUserDto dto, User entity)
    {
        entity.DisplayName = dto.DisplayName.Trim();

        // Ny stamp, når rettigheder eller aktiv-status ændres, så ændringen slår igennem med det samme.
        if (entity.IsAdmin != dto.IsAdmin || entity.IsActive != dto.IsActive)
        {
            entity.IsAdmin = dto.IsAdmin;
            entity.IsActive = dto.IsActive;
            entity.SecurityStamp = Guid.NewGuid();
        }
    }
}
