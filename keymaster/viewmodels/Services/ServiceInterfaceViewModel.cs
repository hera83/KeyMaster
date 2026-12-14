namespace keymaster.ViewModels.Services;

/// <summary>Et kort på fanen Overblik for KeyController, REST eller MCP.</summary>
public class ServiceInterfaceViewModel
{
    public string Name { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public string? Url { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public string StatusTone { get; set; } = "gray";
    public string Help { get; set; } = string.Empty;
}
