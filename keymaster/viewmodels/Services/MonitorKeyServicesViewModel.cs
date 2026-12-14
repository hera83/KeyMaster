using System.ComponentModel.DataAnnotations;

namespace keymaster.ViewModels.Services;

/// <summary>Tilføj eller skift overvågningsnøglen (valgfri nøgle med læseadgang til REST- og MCP-checks).</summary>
public class MonitorKeyServicesViewModel
{
    public ServiceHeaderViewModel Header { get; set; } = new();
    public bool HasMonitorKey { get; set; }
    public DateTime? RotatedAt { get; set; }

    [Required(ErrorMessage = "Skriv overvågningsnøglen.")]
    [StringLength(1000, ErrorMessage = "Nøglen må højst være {1} tegn.")]
    [DataType(DataType.Password)]
    [Display(Name = "Overvågningsnøgle")]
    public string MonitorKey { get; set; } = string.Empty;
}
