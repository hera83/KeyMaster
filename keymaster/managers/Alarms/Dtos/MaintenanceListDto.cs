using keymaster.Repositories.MaintenanceWindows.Dtos;

namespace keymaster.Managers.Alarms.Dtos;

/// <summary>Vedligeholdelsesvinduerne, brugeren har adgang til: aktive, planlagte og dem, der er slut inden for 30 dage.</summary>
public class MaintenanceListDto
{
    public DateTime Now { get; set; }
    public List<MaintenanceWindowDto> Windows { get; set; } = [];
}
