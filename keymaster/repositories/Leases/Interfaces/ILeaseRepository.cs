using keymaster.Repositories.Leases.Dtos;

namespace keymaster.Repositories.Leases.Interfaces;

public interface ILeaseRepository
{
    /// <summary>
    /// Tager leasen atomisk. True, hvis den var fri, udløbet eller allerede ejet af owner (så forlænges den).
    /// False, hvis en anden ejer har den. Virker også på tværs af instanser, der deler databasen.
    /// </summary>
    Task<bool> TryAcquireAsync(string name, string owner, TimeSpan duration, CancellationToken cancellationToken = default);

    /// <summary>Slipper leasen, hvis owner ejer den.</summary>
    Task<bool> ReleaseAsync(string name, string owner, CancellationToken cancellationToken = default);

    Task<LeaseDto?> GetAsync(string name, CancellationToken cancellationToken = default);
}
