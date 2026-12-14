namespace keymaster.Services.Smtp.Dtos.Send;

/// <summary>Resultatet af et forsøg. Message er dansk og redigeret med SecretRedactor.</summary>
public sealed class SmtpSendResultDto
{
    public SmtpSendOutcome Outcome { get; init; }

    /// <summary>Fast kode for fejlen, fx smtp.recipient_rejected. Null, når mailen er sendt.</summary>
    public string? ErrorCode { get; init; }

    public string Message { get; init; } = string.Empty;

    /// <summary>SMTP-statuskoden fra serveren (fx 250, 451 eller 550), når serveren svarede.</summary>
    public int? SmtpStatusCode { get; init; }

    public TimeSpan Duration { get; init; }
}
