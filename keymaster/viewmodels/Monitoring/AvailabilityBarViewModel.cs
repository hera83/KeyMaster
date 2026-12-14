namespace keymaster.ViewModels.Monitoring;

public class AvailabilityBarViewModel
{
    /// <summary>Søjlens klasser i tidslinjen: "tick" (oppe), "tick warn", "tick bad" eller "tick unknown" (ingen målinger).</summary>
    public string CssClass { get; set; } = "tick unknown";

    /// <summary>Tidsrummet og andelen, fx "13:00–14:00: 100 % (60 målinger)".</summary>
    public string Title { get; set; } = string.Empty;
}
