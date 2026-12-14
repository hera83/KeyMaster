using keymaster.Data.Models;

namespace keymaster.Repositories.MaintenanceWindows.Dtos;

public class CreateMaintenanceWindowDto
{
    public AlarmScope Scope { get; set; }
    public ServiceEnvironment? Environment { get; set; }
    public Guid? ServiceId { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = string.Empty;
    public Guid? CreatedById { get; set; }
}
