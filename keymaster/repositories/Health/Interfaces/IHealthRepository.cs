namespace keymaster.Repositories.Health.Interfaces;

public interface IHealthRepository
{
    Task<bool> IsDatabaseReadyAsync(CancellationToken cancellationToken = default);
}
