namespace keymaster.Managers.Mail.Dtos;

public enum MailActionResult
{
    Success,
    NotFound,

    /// <summary>Ugyldigt input. Feltet og beskeden står i MailActionResultDto.</summary>
    Invalid,

    /// <summary>Ændret af en anden, siden siden blev åbnet.</summary>
    Concurrency,

    /// <summary>Mailen er i en tilstand, hvor handlingen ikke er tilladt.</summary>
    InvalidState,

    /// <summary>SMTP er ikke sat op.</summary>
    NotConfigured
}
