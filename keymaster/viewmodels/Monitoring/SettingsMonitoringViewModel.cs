using keymaster.ViewModels.Services;

namespace keymaster.ViewModels.Monitoring;

/// <summary>Kontrolindstillinger: alle servicens kontroller og formularen til den valgte.</summary>
public class SettingsMonitoringViewModel
{
    public ServiceHeaderViewModel Header { get; set; } = new();
    public List<CheckRowViewModel> Checks { get; set; } = [];
    public CheckSettingsFormViewModel Form { get; set; } = new();
    public bool HasMonitorKey { get; set; }
}
