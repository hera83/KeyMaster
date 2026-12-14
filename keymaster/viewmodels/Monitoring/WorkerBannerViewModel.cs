namespace keymaster.ViewModels.Monitoring;

/// <summary>Om overvågningens baggrundsjob kører. Vises som advarslen "Overvågningen kører ikke".</summary>
public class WorkerBannerViewModel
{
    public bool IsAlive { get; set; }
    public bool RunsHere { get; set; }
    public DateTime? LastBeatAt { get; set; }
}
