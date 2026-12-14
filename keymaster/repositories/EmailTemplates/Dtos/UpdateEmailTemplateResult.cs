namespace keymaster.Repositories.EmailTemplates.Dtos;

public enum UpdateEmailTemplateResult
{
    Success,
    NotFound,

    /// <summary>Skabelonen er ændret af en anden, siden den blev hentet.</summary>
    Concurrency
}
