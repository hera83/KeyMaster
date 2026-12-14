namespace keymaster.Managers.Notifications.Dtos;

/// <summary>Ét trin i en nøgles påmindelser med tidspunkt og modtagere.</summary>
public class KeyExpiryPlanStepDto
{
    /// <summary>Dage før udløb. Null: ved udløb.</summary>
    public int? DaysBefore { get; set; }

    public DateTime DueAt { get; set; }
    public KeyExpiryPlanStepState State { get; set; }
    public bool Escalated { get; set; }
    public List<string> Recipients { get; set; } = [];
}
