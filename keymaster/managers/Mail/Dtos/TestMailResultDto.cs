using keymaster.Services.Smtp.Dtos.Send;

namespace keymaster.Managers.Mail.Dtos;

public class TestMailResultDto
{
    public MailActionResult Result { get; set; }
    public SmtpSendOutcome? Outcome { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid? JobId { get; set; }
}
