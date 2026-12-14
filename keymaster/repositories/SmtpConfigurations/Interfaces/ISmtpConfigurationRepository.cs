using keymaster.Repositories.SmtpConfigurations.Dtos;

namespace keymaster.Repositories.SmtpConfigurations.Interfaces;

public interface ISmtpConfigurationRepository
{
    /// <summary>Den eneste række, eller null, når SMTP aldrig er sat op.</summary>
    Task<SmtpConfigurationDto?> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Opretter eller retter rækken. expectedStamp er ConcurrencyStamp fra GetAsync (null, når der ingen række var).
    /// Concurrency, når en anden har gemt i mellemtiden.
    /// </summary>
    Task<(SaveSmtpConfigurationResult Result, SmtpConfigurationDto? Configuration)> SaveAsync(
        SaveSmtpConfigurationDto dto, Guid? expectedStamp, CancellationToken cancellationToken = default);
}
