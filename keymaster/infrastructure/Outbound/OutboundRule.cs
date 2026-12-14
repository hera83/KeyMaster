using keymaster.Data.Models;

namespace keymaster.Infrastructure.Outbound;

/// <summary>En tilladt destination, som OutboundPolicy bruger: mønster, evt. port, evt. formål og om http er tilladt.</summary>
public sealed record OutboundRule(DestinationPattern Pattern, int? Port, OutboundPurpose? Purpose, bool AllowHttp)
{
    public bool Covers(string host, int port, System.Net.IPAddress address, OutboundPurpose purpose) =>
        (Port is null || Port == port) &&
        (Purpose is null || Purpose == purpose) &&
        Pattern.Matches(host, address);
}
