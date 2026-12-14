using keymaster.Data.Models;

namespace keymaster.Repositories.Services.Dtos;

/// <summary>Kort beskrivelse af en service til valglister, fx adgang pr. service på brugersiden.</summary>
public class ServiceSummaryDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ServiceEnvironment Environment { get; set; }
    public ServiceStatus Status { get; set; }
}
