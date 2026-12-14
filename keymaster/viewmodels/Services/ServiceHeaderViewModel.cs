using keymaster.Data.Models;

namespace keymaster.ViewModels.Services;

/// <summary>Navn, miljø og status øverst på servicens sider.</summary>
public class ServiceHeaderViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string EnvironmentText { get; set; } = string.Empty;
    public ServiceStatus Status { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public string StatusTone { get; set; } = "gray";
    public string StatusDescription { get; set; } = string.Empty;
}
