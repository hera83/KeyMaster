using System.Net;

namespace keymaster.Infrastructure.Outbound;

public class DnsHostResolver : IHostResolver
{
    public async Task<IReadOnlyList<IPAddress>> ResolveAsync(string host, CancellationToken cancellationToken = default)
    {
        var value = DestinationPattern.NormalizeRequestHost(host);
        if (IPAddress.TryParse(value, out var address))
        {
            return [address];
        }

        return await Dns.GetHostAddressesAsync(value, cancellationToken);
    }
}
