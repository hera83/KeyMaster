using System.Diagnostics;
using System.Net.Security;
using System.Net.Sockets;
using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Outbound;
using keymaster.Services.Smtp.Dtos.Send;
using keymaster.Services.Smtp.Interfaces;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace keymaster.Services.Smtp;

/// <summary>
/// Sender mails med SMTP (MailKit). Light pattern uden HTTP: forbindelsen kommer pr. kald fra MailManager, og fejl returneres
/// klassificeret (SmtpErrorClassifier) i stedet for som en SmtpException (se services.md og projektlagets afvigelser).
/// Værten kontrolleres med OutboundPolicy (formålet Smtp), og der forbindes kun til de kontrollerede adresser, så DNS
/// rebinding ikke kan sende mailen et andet sted hen. Krypteret SMTP svarer til https og ukrypteret til http, som kræver en
/// tilladt destination med Tillad http. Certifikat og værtsnavn valideres altid.
/// </summary>
public class SmtpService(OutboundPolicy policy) : ISmtpService
{
    /// <summary>Navnet i EHLO. Maskinens eget navn sendes ikke.</summary>
    public const string LocalDomain = "keymaster";

    public async Task<SmtpSendResultDto> SendAsync(SmtpConnectionDto connection, OutgoingEmailDto email, CancellationToken cancellationToken = default)
    {
        var started = Stopwatch.GetTimestamp();
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(connection.Timeout);
        var token = timeoutSource.Token;
        try
        {
            if (connection.Security == SmtpSecurity.None && !string.IsNullOrEmpty(connection.UserName))
            {
                return Result(SmtpSendOutcome.PermanentFailure, "smtp.insecure_login",
                    "KeyMaster logger aldrig ind på en ukrypteret forbindelse. Vælg STARTTLS eller SSL/TLS, eller fjern brugernavnet.", null, started);
            }

            var message = BuildMessage(connection, email);
            var scheme = connection.Security == SmtpSecurity.None ? Uri.UriSchemeHttp : Uri.UriSchemeHttps;
            var addresses = await policy.AuthorizeConnectionAsync(connection.Host, connection.Port, scheme, OutboundPurpose.Smtp, token);
            await using var network = await OutboundHttpHandlerFactory.ConnectToAsync(addresses, connection.Port, token);

            using var client = new SmtpClient
            {
                Timeout = (int)connection.Timeout.TotalMilliseconds,
                LocalDomain = LocalDomain,
                CheckCertificateRevocation = false,
                // Kun et gyldigt certifikat til det rigtige værtsnavn godkendes. Valideringen slås aldrig fra.
                ServerCertificateValidationCallback = (_, _, _, errors) => errors == SslPolicyErrors.None
            };

            await client.ConnectAsync(network, connection.Host, connection.Port, Options(connection.Security), token);
            if (!string.IsNullOrEmpty(connection.UserName))
            {
                await client.AuthenticateAsync(connection.UserName, connection.Password ?? string.Empty, token);
            }

            var response = await client.SendAsync(message, token);
            try
            {
                await client.DisconnectAsync(true, token);
            }
            catch (Exception ex) when (ex is IOException or SocketException or ProtocolException or OperationCanceledException && !cancellationToken.IsCancellationRequested)
            {
                // Mailen er modtaget. En fejl ved QUIT ændrer ikke udfaldet.
            }

            return Result(SmtpSendOutcome.Sent, null, Clean($"SMTP-serveren tog imod mailen: {response}", connection), 250, started);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (SmtpErrorClassifier.Classify(ex, connection, timeoutSource.IsCancellationRequested) is { } error)
        {
            return Result(error.Outcome, error.ErrorCode, Clean(error.Message, connection), error.SmtpStatusCode, started);
        }
    }

    /// <summary>Bygger mailen. Emne og navne renses for linjeskift og kontroltegn, så de ikke kan tilføje headere.</summary>
    public static MimeMessage BuildMessage(SmtpConnectionDto connection, OutgoingEmailDto email)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(MailHeaderHelper.Clean(connection.SenderName), MailboxAddress.Parse(ParserOptions.Default, connection.SenderAddress).Address));
        message.To.Add(MailboxAddress.Parse(ParserOptions.Default, email.To));
        message.Subject = MailHeaderHelper.Clean(email.Subject);
        message.MessageId = email.MessageId;
        message.Date = DateTimeOffset.UtcNow;

        // RFC 3834: automatisk sendt, så autosvar ikke sendes tilbage.
        message.Headers.Add("Auto-Submitted", "auto-generated");

        message.Body = new BodyBuilder { TextBody = email.TextBody, HtmlBody = email.HtmlBody }.ToMessageBody();
        return message;
    }

    private static SecureSocketOptions Options(SmtpSecurity security) => security switch
    {
        SmtpSecurity.SslOnConnect => SecureSocketOptions.SslOnConnect,
        SmtpSecurity.None => SecureSocketOptions.None,
        _ => SecureSocketOptions.StartTls
    };

    /// <summary>Beskeder fra serveren redigeres, og adgangskoden fjernes, hvis den mod forventning står i teksten.</summary>
    private static string Clean(string message, SmtpConnectionDto connection)
    {
        if (!string.IsNullOrEmpty(connection.Password) && connection.Password.Length >= 4)
        {
            message = message.Replace(connection.Password, "[REDACTED]", StringComparison.Ordinal);
        }

        return SecretRedactor.Redact(message).Truncate(900);
    }

    private static SmtpSendResultDto Result(SmtpSendOutcome outcome, string? errorCode, string message, int? statusCode, long started) => new()
    {
        Outcome = outcome,
        ErrorCode = errorCode,
        Message = message,
        SmtpStatusCode = statusCode,
        Duration = Stopwatch.GetElapsedTime(started)
    };
}
