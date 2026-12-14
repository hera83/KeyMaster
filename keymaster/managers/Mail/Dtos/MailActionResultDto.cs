namespace keymaster.Managers.Mail.Dtos;

/// <summary>Udfaldet af en ændring. Ved Invalid står feltet (navnet på Dto'ens property) og en dansk besked.</summary>
public class MailActionResultDto
{
    public MailActionResult Result { get; set; }
    public string? Field { get; set; }
    public string? Message { get; set; }

    public static MailActionResultDto Of(MailActionResult result) => new() { Result = result };

    public static MailActionResultDto Invalid(string field, string message) =>
        new() { Result = MailActionResult.Invalid, Field = field, Message = message };
}
