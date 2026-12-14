using keymaster.Data.Models;

namespace keymaster.Repositories.Services.Dtos;

/// <summary>En række i listen over services.</summary>
public class ServiceListItemDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ServiceEnvironment Environment { get; set; }
    public string? Group { get; set; }
    public string? Description { get; set; }
    public string? OwnerName { get; set; }
    public ServiceStatus Status { get; set; }
    public string? KeyControllerUrl { get; set; }
    public bool HasRest { get; set; }
    public bool HasMcp { get; set; }
    public DateTime UpdatedAt { get; set; }
}
