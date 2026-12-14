using System.Security.Claims;
using keymaster.Data.Models;
using keymaster.Repositories.Services.Dtos;
using keymaster.Repositories.UserServiceScopes.Interfaces;

namespace keymaster.Infrastructure.Authentication;

/// <summary>
/// Hvilke services en bruger har adgang til (adgang pr. service). Administratorer har altid adgang til alle.
/// Andre roller har adgang til de miljøer og services, der står i UserServiceScopes. Scoped, så opslaget sker én gang pr. request.
/// Bruges til at filtrere lister og af <see cref="ServiceAccessHandler"/>, der kontrollerer adgangen til den enkelte service.
/// </summary>
public class ServiceAccess(IUserServiceScopeRepository userServiceScopeRepository)
{
    private readonly Dictionary<Guid, ServiceAccessDto> cache = [];

    public async Task<ServiceAccessDto> GetAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default)
    {
        if (user.Identity?.IsAuthenticated != true || UserPrincipalFactory.GetUserId(user) is not { } userId)
        {
            return new ServiceAccessDto();
        }

        if (UserPrincipalFactory.GetRole(user) == UserRole.Administrator)
        {
            return new ServiceAccessDto { AllServices = true };
        }

        if (cache.TryGetValue(userId, out var cached))
        {
            return cached;
        }

        var scopes = await userServiceScopeRepository.GetByUserAsync(userId, cancellationToken);
        var access = new ServiceAccessDto { Environments = scopes.Environments, ServiceIds = scopes.ServiceIds };
        cache[userId] = access;
        return access;
    }
}
