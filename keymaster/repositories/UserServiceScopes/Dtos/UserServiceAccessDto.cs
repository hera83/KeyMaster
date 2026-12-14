using keymaster.Data.Models;

namespace keymaster.Repositories.UserServiceScopes.Dtos;

/// <summary>En brugers adgang: hele miljøer (også services, der kommer til senere) og enkelte services.</summary>
public class UserServiceAccessDto
{
    public List<ServiceEnvironment> Environments { get; set; } = [];
    public List<Guid> ServiceIds { get; set; } = [];
}
