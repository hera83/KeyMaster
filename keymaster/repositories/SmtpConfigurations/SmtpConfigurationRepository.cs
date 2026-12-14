using keymaster.Data;
using keymaster.Data.Configurations;
using keymaster.Data.Models;
using keymaster.Repositories.SmtpConfigurations.Dtos;
using keymaster.Repositories.SmtpConfigurations.Interfaces;
using keymaster.Repositories.SmtpConfigurations.Mappers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Repositories.SmtpConfigurations;

/// <summary>SMTP-forbindelsen: højst én række med id'et SmtpConfigurationConfiguration.SingletonId.</summary>
public class SmtpConfigurationRepository(KeyMasterDbContext dbContext) : ISmtpConfigurationRepository
{
    public Task<SmtpConfigurationDto?> GetAsync(CancellationToken cancellationToken = default) =>
        dbContext.SmtpConfigurations.AsNoTracking()
            .Where(x => x.Id == SmtpConfigurationConfiguration.SingletonId)
            .Select(SmtpConfigurationMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<(SaveSmtpConfigurationResult Result, SmtpConfigurationDto? Configuration)> SaveAsync(
        SaveSmtpConfigurationDto dto, Guid? expectedStamp, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.SmtpConfigurations.FirstOrDefaultAsync(x => x.Id == SmtpConfigurationConfiguration.SingletonId, cancellationToken);
        if (entity is null)
        {
            if (expectedStamp is not null)
            {
                return (SaveSmtpConfigurationResult.Concurrency, null);
            }

            entity = new SmtpConfiguration { Id = SmtpConfigurationConfiguration.SingletonId };
            dto.ApplyTo(entity);
            dbContext.SmtpConfigurations.Add(entity);
        }
        else
        {
            if (entity.ConcurrencyStamp != expectedStamp)
            {
                return (SaveSmtpConfigurationResult.Concurrency, null);
            }

            dto.ApplyTo(entity);
            entity.ConcurrencyStamp = Guid.NewGuid();
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is DbUpdateConcurrencyException || ex is DbUpdateException { InnerException: SqliteException { SqliteExtendedErrorCode: 1555 } })
        {
            // En anden har gemt samtidig (ændret stempel eller oprettet rækken først).
            dbContext.ChangeTracker.Clear();
            return (SaveSmtpConfigurationResult.Concurrency, null);
        }

        return (SaveSmtpConfigurationResult.Success, entity.ToDto());
    }
}
