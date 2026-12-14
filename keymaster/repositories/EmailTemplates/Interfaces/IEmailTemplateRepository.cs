using keymaster.Data.Models;
using keymaster.Repositories.EmailTemplates.Dtos;

namespace keymaster.Repositories.EmailTemplates.Interfaces;

public interface IEmailTemplateRepository
{
    /// <summary>Alle skabeloner i rækkefølgen af EmailTemplateType.</summary>
    Task<List<EmailTemplateDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<EmailTemplateDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<EmailTemplateDto?> GetByTypeAsync(EmailTemplateType type, CancellationToken cancellationToken = default);

    /// <summary>Retter emne og indhold og tæller Version op. Concurrency, når ConcurrencyStamp er ændret.</summary>
    Task<(UpdateEmailTemplateResult Result, EmailTemplateDto? Template)> UpdateAsync(
        Guid id, UpdateEmailTemplateDto dto, Guid expectedStamp, CancellationToken cancellationToken = default);
}
