namespace keymaster.Repositories.SmtpConfigurations.Dtos;

public enum SaveSmtpConfigurationResult
{
    Success,

    /// <summary>Konfigurationen er ændret af en anden, siden den blev hentet.</summary>
    Concurrency
}
