using keymaster.ViewModels.Shared;

namespace keymaster.ViewModels.Services;

/// <summary>Servicens side, fanen Overblik.</summary>
public class DetailsServicesViewModel
{
    public ServiceHeaderViewModel Header { get; set; } = new();
    public string? Group { get; set; }
    public string? OwnerName { get; set; }
    public string? OwnerEmail { get; set; }
    public string? Version { get; set; }
    public string ProjectTypeText { get; set; } = string.Empty;
    public string? BaseUrl { get; set; }
    public string? OpenApiUrl { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? ActivatedAt { get; set; }
    public DateTime? ArchivedAt { get; set; }
    public string? ArchivedReason { get; set; }
    public List<ServiceInterfaceViewModel> Interfaces { get; set; } = [];
    public List<ServiceKeyViewModel> Keys { get; set; } = [];

    /// <summary>Administrator: kan rette, skifte nøgler, arkivere og gendanne.</summary>
    public bool CanManage { get; set; }

    public bool IsArchived { get; set; }
    public bool CanPause { get; set; }
    public bool CanResume { get; set; }
    public bool HasMonitorKey { get; set; }

    /// <summary>Overvågningsnøglen og knappen Skift overvågningsnøgle.</summary>
    public MonitorKeyActionViewModel MonitorKey { get; set; } = new();
}
