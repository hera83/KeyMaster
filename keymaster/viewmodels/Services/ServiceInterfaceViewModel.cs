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

    /// <summary>Overvågningens seneste besked om grænsefladen, fx "Svarede 200 på 120 ms.".</summary>
    public string? StatusMessage { get; set; }

    /// <summary>Statussens forklaring, vist som title på chippen.</summary>
    public string? StatusDescription { get; set; }

    public string StatusIcon { get; set; } = "info";

    /// <summary>Kun KeyController: synkroniseringen af nøglerne (fx Synkroniseret), som vises ved siden af overvågningens status.</summary>
    public string? SyncText { get; set; }

    public string SyncTone { get; set; } = "gray";

    public string? SyncDescription { get; set; }
}
