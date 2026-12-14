using keymaster.Data.Models;
using keymaster.Repositories.UserServiceScopes.Dtos;

namespace keymaster.Repositories.UserServiceScopes.Mappers;

public static class UserServiceScopeMapper
{
    public static UserServiceAccessDto ToDto(this IEnumerable<UserServiceScope> scopes)
    {
        var list = scopes.ToList();
        return new UserServiceAccessDto
        {
            Environments = [.. list.Where(x => x.Environment is not null).Select(x => x.Environment!.Value).Distinct().Order()],
            ServiceIds = [.. list.Where(x => x.ServiceId is not null).Select(x => x.ServiceId!.Value).Distinct()]
        };
    }

    public static IEnumerable<UserServiceScope> ToEntities(this UserServiceAccessDto dto, Guid userId) =>
        dto.Environments.Distinct().Select(environment => new UserServiceScope { UserId = userId, Environment = environment })
            .Concat(dto.ServiceIds.Distinct().Select(serviceId => new UserServiceScope { UserId = userId, ServiceId = serviceId }));
}
