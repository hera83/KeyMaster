namespace keymaster.ViewModels.Notifications;

public class MailKpiViewModel
{
    public string Label { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string? Detail { get; set; }
    public string Icon { get; set; } = "mail";
    public string? Tone { get; set; }

    /// <summary>Tilstanden, nøgletallet filtrerer på (navnet i NotificationJobState).</summary>
    public string State { get; set; } = string.Empty;
}
