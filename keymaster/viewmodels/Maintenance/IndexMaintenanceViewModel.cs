namespace keymaster.ViewModels.Maintenance;

public class IndexMaintenanceViewModel
{
    /// <summary>Administrator eller Drift: kan planlægge og afslutte vinduer.</summary>
    public bool CanManage { get; set; }

    public List<MaintenanceWindowItemViewModel> Open { get; set; } = [];
    public List<MaintenanceWindowItemViewModel> Ended { get; set; } = [];
}
