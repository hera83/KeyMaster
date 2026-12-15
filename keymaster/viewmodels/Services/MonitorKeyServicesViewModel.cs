using System.ComponentModel.DataAnnotations;
using keymaster.ViewModels.Shared;

namespace keymaster.ViewModels.Services;

/// <summary>Siden Overvågningsnøgle: skift den med ét klik, eller indsæt en nøgle i hånden (valgfri nøgle til REST- og MCP-checks).</summary>
public class MonitorKeyServicesViewModel
{
    public ServiceHeaderViewModel Header { get; set; } = new();
    public bool HasMonitorKey { get; set; }
    public DateTime? RotatedAt { get; set; }

    /// <summary>Den lette vej: KeyMaster laver selv nøglen (knappen Skift overvågningsnøgle).</summary>
    public MonitorKeyActionViewModel MonitorKeyAction { get; set; } = new();

    [Required(ErrorMessage = "Skriv overvågningsnøglen.")]
    [StringLength(1000, ErrorMessage = "Nøglen må højst være {1} tegn.")]
    [DataType(DataType.Password)]
    [Display(Name = "Overvågningsnøgle")]
    public string MonitorKey { get; set; } = string.Empty;
}
