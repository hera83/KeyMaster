namespace keymaster.Managers.Notifications.Dtos;

/// <summary>Udfaldet af at gemme en mailregel. Ved Invalid står feltet (navnet i SaveNotificationRuleDto) og en dansk besked.</summary>
public class NotificationRuleResultDto
{
    public NotificationRuleResult Result { get; set; }
    public string? Field { get; set; }
    public string? Message { get; set; }

    public static NotificationRuleResultDto Of(NotificationRuleResult result) => new() { Result = result };

    public static NotificationRuleResultDto Invalid(string field, string message) =>
        new() { Result = NotificationRuleResult.Invalid, Field = field, Message = message };
}
