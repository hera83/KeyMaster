namespace keymaster.ViewModels.Alarms;

/// <summary>En linje i hændelsens tidslinje.</summary>
public class IncidentEventViewModel
{
    public DateTime At { get; set; }
    public string KindText { get; set; } = string.Empty;
    /// <summary>Farven på prikken i tidslinjen: red, amber, green eller tom (blå).</summary>
    public string Tone { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public string Actor { get; set; } = string.Empty;
}
