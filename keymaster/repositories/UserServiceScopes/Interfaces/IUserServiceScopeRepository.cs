using keymaster.Repositories.UserServiceScopes.Dtos;

namespace keymaster.Repositories.UserServiceScopes.Interfaces;

public interface IUserServiceScopeRepository
{
    Task<UserServiceAccessDto> GetByUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Erstatter brugerens adgang i én transaktion. Ukendte services ignoreres. False, hvis brugeren ikke findes.</summary>
    Task<bool> ReplaceAsync(Guid userId, UserServiceAccessDto access, CancellationToken cancellationToken = default);
}
