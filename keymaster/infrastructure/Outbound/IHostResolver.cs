using System.Net;

namespace keymaster.Infrastructure.Outbound;

/// <summary>Slår en vært op i DNS. Testene erstatter den for at simulere DNS rebinding.</summary>
public interface IHostResolver
{
    Task<IReadOnlyList<IPAddress>> ResolveAsync(string host, CancellationToken cancellationToken = default);
}
