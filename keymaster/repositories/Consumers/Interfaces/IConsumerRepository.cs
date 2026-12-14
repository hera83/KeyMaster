using keymaster.Repositories.Consumers.Dtos;
using keymaster.Repositories.Services.Dtos;

namespace keymaster.Repositories.Consumers.Interfaces;

public interface IConsumerRepository
{
    /// <summary>Alle forbrugere sorteret efter navn med antal services og nøgler inden for brugerens adgang.</summary>
    Task<List<ConsumerListItemDto>> SearchAsync(ServiceAccessDto access, CancellationToken cancellationToken = default);

    /// <summary>Alle forbrugere sorteret efter navn (til valglister).</summary>
    Task<List<ConsumerDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<ConsumerDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Opretter forbrugeren. Et navn, der findes i forvejen, afvises.</summary>
    Task<(SaveConsumerResult Result, ConsumerDto? Consumer)> CreateAsync(SaveConsumerDto dto, CancellationToken cancellationToken = default);

    Task<(SaveConsumerResult Result, ConsumerDto? Consumer)> UpdateAsync(Guid id, SaveConsumerDto dto, CancellationToken cancellationToken = default);

    /// <summary>Sletter forbrugeren. Nøglerne beholdes og mister kun koblingen til forbrugeren. True, hvis den fandtes.</summary>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
