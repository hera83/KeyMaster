using keymaster.Repositories.AllowedDestinations.Dtos;

namespace keymaster.Repositories.AllowedDestinations.Interfaces;

public interface IAllowedDestinationRepository
{
    Task<List<AllowedDestinationDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<AllowedDestinationDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Opretter destinationen, eller returnerer null, hvis samme vært, port og formål findes.</summary>
    Task<AllowedDestinationDto?> CreateAsync(SaveAllowedDestinationDto dto, CancellationToken cancellationToken = default);

    Task<(SaveAllowedDestinationResult Result, AllowedDestinationDto? Destination)> UpdateAsync(Guid id, SaveAllowedDestinationDto dto, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
