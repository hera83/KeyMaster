using keymaster.Data.Models;

namespace keymaster.Repositories.Services.Dtos;

/// <summary>
/// De services, en bruger må se: alle (administratorer), eller dem i bestemte miljøer og enkelte services.
/// Standardværdien giver ingen adgang.
/// </summary>
public class ServiceAccessDto
{
    public bool AllServices { get; set; }
    public List<ServiceEnvironment> Environments { get; set; } = [];
    public List<Guid> ServiceIds { get; set; } = [];

    public bool Allows(Guid serviceId, ServiceEnvironment environment) =>
        AllServices || Environments.Contains(environment) || ServiceIds.Contains(serviceId);
}
