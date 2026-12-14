using keymaster.Data;
using keymaster.Data.Models;
using keymaster.Repositories.EmailTemplates.Dtos;
using keymaster.Repositories.EmailTemplates.Interfaces;
using keymaster.Repositories.EmailTemplates.Mappers;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Repositories.EmailTemplates;

/// <summary>E-mailskabelonerne. Der er én pr. type (unikt indeks), og de oprettes af EmailTemplateSeeder.</summary>
public class EmailTemplateRepository(KeyMasterDbContext dbContext) : IEmailTemplateRepository
{
    public async Task<List<EmailTemplateDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        (await dbContext.EmailTemplates.AsNoTracking()
            .Select(EmailTemplateMapper.ToDtoExpression)
            .ToListAsync(cancellationToken))
        .OrderBy(x => x.Type)
        .ToList();

    public Task<EmailTemplateDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.EmailTemplates.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(EmailTemplateMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<EmailTemplateDto?> GetByTypeAsync(EmailTemplateType type, CancellationToken cancellationToken = default) =>
        dbContext.EmailTemplates.AsNoTracking()
            .Where(x => x.Type == type)
            .Select(EmailTemplateMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<(UpdateEmailTemplateResult Result, EmailTemplateDto? Template)> UpdateAsync(
        Guid id, UpdateEmailTemplateDto dto, Guid expectedStamp, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.EmailTemplates.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return (UpdateEmailTemplateResult.NotFound, null);
        }

        if (entity.ConcurrencyStamp != expectedStamp)
        {
            return (UpdateEmailTemplateResult.Concurrency, null);
        }

        dto.ApplyTo(entity);
        entity.Version++;
        entity.ConcurrencyStamp = Guid.NewGuid();
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            dbContext.ChangeTracker.Clear();
            return (UpdateEmailTemplateResult.Concurrency, null);
        }

        return (UpdateEmailTemplateResult.Success, entity.ToDto());
    }
}
