namespace keymaster.ViewModels.Monitoring;

/// <summary>Tilgængelighed som søjler (én pr. time) og procent.</summary>
public class AvailabilityViewModel
{
    public List<AvailabilityBarViewModel> Bars { get; set; } = [];

    /// <summary>Fx "99,8 %" eller "–".</summary>
    public string PercentText { get; set; } = "–";

    /// <summary>Teksten til skærmlæsere (aria-label), fx "Tilgængelighed de seneste 24 timer: 99,8 %".</summary>
    public string Label { get; set; } = string.Empty;
}
