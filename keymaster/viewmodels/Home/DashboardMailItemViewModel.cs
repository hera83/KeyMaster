namespace keymaster.ViewModels.Home;

/// <summary>En af de seneste mails på kortet Notifikationer.</summary>
public class DashboardMailItemViewModel
{
    public Guid Id { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Recipient { get; set; } = string.Empty;
    public string StateText { get; set; } = string.Empty;
    public string StateTone { get; set; } = "gray";
    public DateTime At { get; set; }
}
