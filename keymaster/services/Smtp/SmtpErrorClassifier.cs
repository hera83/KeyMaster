using System.Net.Sockets;
using keymaster.Data.Models;
using keymaster.Infrastructure.Outbound;
using keymaster.Services.Smtp.Dtos.Send;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace keymaster.Services.Smtp;

/// <summary>
/// Gør en fejl fra MailKit, netværket eller OutboundPolicy til et udfald: midlertidig (mailen prøves igen) eller permanent
/// (dead-letter). Ukendte exceptions klassificeres ikke (null), så programmeringsfejl ikke skjules.
/// </summary>
public static class SmtpErrorClassifier
{
    public sealed record SmtpError(SmtpSendOutcome Outcome, string ErrorCode, string Message, int? SmtpStatusCode);

    public static SmtpError? Classify(Exception exception, SmtpConnectionDto connection, bool timedOut)
    {
        var target = $"{connection.Host}:{connection.Port}";
        return exception switch
        {
            SmtpCommandException command => Command(command),
            AuthenticationException => Permanent("smtp.auth_failed",
                $"SMTP-serveren {target} afviste brugernavn eller adgangskode. Ret dem under Administration → E-mail/SMTP."),
            SslHandshakeException => Permanent("smtp.tls_failed",
                $"TLS-forhandlingen med {target} mislykkedes. Certifikatet er ugyldigt, udløbet eller passer ikke til værtsnavnet {connection.Host}, eller porten passer ikke til krypteringen."),
            NotSupportedException when connection.Security == SmtpSecurity.StartTls => Permanent("smtp.starttls_unsupported",
                $"SMTP-serveren {target} understøtter ikke STARTTLS, så intet er sendt. Vælg en anden port eller kryptering."),
            NotSupportedException notSupported => Permanent("smtp.not_supported", $"SMTP-serveren {target} understøtter ikke det, KeyMaster bad om: {notSupported.Message}"),
            OutboundBlockedException blocked => Permanent("smtp.blocked", connection.Security == SmtpSecurity.None
                ? $"Forbindelsen til {target} er blokeret: {blocked.Reason} Ukrypteret SMTP kræver en tilladt destination med formålet E-mail (SMTP) og Tillad http."
                : $"Forbindelsen til {target} er blokeret: {blocked.Reason}"),
            HttpRequestException { HttpRequestError: HttpRequestError.NameResolutionError } dns => Transient("smtp.dns", dns.Message),
            ParseException or FormatException => Permanent("smtp.invalid_address", "Afsender- eller modtageradressen er ikke en gyldig e-mailadresse."),
            SmtpProtocolException or ProtocolException => Transient("smtp.protocol", $"SMTP-serveren {target} afbrød forbindelsen eller svarede uventet: {exception.Message}"),
            ServiceNotConnectedException or IOException or SocketException => Transient("smtp.connection", $"Forbindelsen til {target} mislykkedes eller blev afbrudt: {exception.Message}"),
            OperationCanceledException when timedOut => Transient("smtp.timeout",
                $"SMTP-serveren {target} svarede ikke inden for {connection.Timeout.TotalSeconds:0} sekunder."),
            _ => null
        };
    }

    private static SmtpError Command(SmtpCommandException exception)
    {
        var status = (int)exception.StatusCode;
        var code = exception.ErrorCode switch
        {
            SmtpErrorCode.RecipientNotAccepted => "smtp.recipient_rejected",
            SmtpErrorCode.SenderNotAccepted => "smtp.sender_rejected",
            SmtpErrorCode.MessageNotAccepted => "smtp.message_rejected",
            _ => "smtp.unexpected_status"
        };
        var what = exception.ErrorCode switch
        {
            SmtpErrorCode.RecipientNotAccepted => "afviste modtageren",
            SmtpErrorCode.SenderNotAccepted => "afviste afsenderen",
            SmtpErrorCode.MessageNotAccepted => "afviste mailen",
            _ => "svarede uventet"
        };
        var message = $"SMTP-serveren {what} ({status}): {exception.Message}";

        // 4xx er midlertidigt (fx 421 og 451), 5xx er permanent (fx 550 og 554).
        return status is >= 400 and < 500
            ? new SmtpError(SmtpSendOutcome.TransientFailure, code, message, status)
            : new SmtpError(SmtpSendOutcome.PermanentFailure, code, message, status);
    }

    private static SmtpError Transient(string code, string message) => new(SmtpSendOutcome.TransientFailure, code, message, null);

    private static SmtpError Permanent(string code, string message) => new(SmtpSendOutcome.PermanentFailure, code, message, null);
}
