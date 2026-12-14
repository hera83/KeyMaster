namespace keymaster.Services.Smtp.Dtos.Send;

/// <summary>Udfaldet af et forsøg på at sende en mail.</summary>
public enum SmtpSendOutcome
{
    /// <summary>SMTP-serveren tog imod mailen.</summary>
    Sent,

    /// <summary>Fejlen kan gå over (4xx, netværk, timeout, DNS). Mailen må prøves igen.</summary>
    TransientFailure,

    /// <summary>Fejlen går ikke over af sig selv (5xx, login, certifikat, blokeret adresse, ugyldig adresse).</summary>
    PermanentFailure
}
