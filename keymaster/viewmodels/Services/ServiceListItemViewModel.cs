using keymaster.Data.Models;

namespace keymaster.ViewModels.Services;

public class ServiceListItemViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string EnvironmentText { get; set; } = string.Empty;
    public string? Group { get; set; }
    public string? OwnerName { get; set; }
    public ServiceStatus Status { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public string StatusTone { get; set; } = "gray";
    public string? KeyControllerUrl { get; set; }
    public bool HasRest { get; set; }
    public bool HasMcp { get; set; }
}
