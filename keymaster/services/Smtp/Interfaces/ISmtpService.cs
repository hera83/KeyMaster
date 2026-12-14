using keymaster.Services.Smtp.Dtos.Send;

namespace keymaster.Services.Smtp.Interfaces;

public interface ISmtpService
{
    /// <summary>
    /// Sender én mail med én forbindelse. Kaster ikke ved fejl fra serveren eller netværket: resultatet er klassificeret som
    /// Sent, TransientFailure eller PermanentFailure. Gentager aldrig selv. Kaster kun ved kalderens annullering og ved
    /// ukendte fejl (programmeringsfejl).
    /// </summary>
    Task<SmtpSendResultDto> SendAsync(SmtpConnectionDto connection, OutgoingEmailDto email, CancellationToken cancellationToken = default);
}
