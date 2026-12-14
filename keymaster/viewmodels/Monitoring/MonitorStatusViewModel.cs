namespace keymaster.ViewModels.Monitoring;

/// <summary>En status som chip: tekst, farve og ikon, og forklaringen (som title og under chippen).</summary>
public class MonitorStatusViewModel
{
    public string Text { get; set; } = string.Empty;
    public string Tone { get; set; } = "gray";
    public string Icon { get; set; } = "info";

    /// <summary>Hvad statussen betyder (fra MonitorStatus).</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Den konkrete forklaring fra seneste måling, fx "HTTP 200 på 12 ms.".</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>Årsagen, når den er en anden end Ingen, fx "Timeout".</summary>
    public string? ReasonText { get; set; }
}
