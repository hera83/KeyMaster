using System.Net;
using System.Net.Sockets;

namespace keymaster.Infrastructure.Outbound;

/// <summary>
/// Klassificerer IP-adresser til SSRF-beskyttelsen. IPv4-adresser, der er pakket ind i IPv6
/// (IPv4-mapped, IPv4-compatible, NAT64 og 6to4), klassificeres som den IPv4-adresse, de peger på.
/// </summary>
public static class OutboundAddress
{
    // Rækkefølgen betyder noget: de mest specifikke net står først.
    private static readonly (IPNetwork Network, OutboundAddressClass Class, string Label)[] Ranges =
    [
        // Metadata-tjenester i skyen.
        (IPNetwork.Parse("169.254.169.254/32"), OutboundAddressClass.Blocked, "en metadata-adresse"),
        (IPNetwork.Parse("100.100.100.200/32"), OutboundAddressClass.Blocked, "en metadata-adresse"),
        (IPNetwork.Parse("168.63.129.16/32"), OutboundAddressClass.Blocked, "en metadata-adresse"),
        (IPNetwork.Parse("fd00:ec2::254/128"), OutboundAddressClass.Blocked, "en metadata-adresse"),

        // IPv4
        (IPNetwork.Parse("0.0.0.0/8"), OutboundAddressClass.Blocked, "en 0.0.0.0-adresse"),
        (IPNetwork.Parse("127.0.0.0/8"), OutboundAddressClass.Loopback, "loopback"),
        (IPNetwork.Parse("169.254.0.0/16"), OutboundAddressClass.Blocked, "link-local"),
        (IPNetwork.Parse("192.0.0.0/24"), OutboundAddressClass.Blocked, "et reserveret net"),
        (IPNetwork.Parse("224.0.0.0/4"), OutboundAddressClass.Blocked, "multicast"),
        (IPNetwork.Parse("240.0.0.0/4"), OutboundAddressClass.Blocked, "et reserveret net (eller broadcast)"),
        (IPNetwork.Parse("10.0.0.0/8"), OutboundAddressClass.Private, "et privat net"),
        (IPNetwork.Parse("172.16.0.0/12"), OutboundAddressClass.Private, "et privat net"),
        (IPNetwork.Parse("192.168.0.0/16"), OutboundAddressClass.Private, "et privat net"),
        (IPNetwork.Parse("100.64.0.0/10"), OutboundAddressClass.Private, "et privat net (CGNAT)"),
        (IPNetwork.Parse("198.18.0.0/15"), OutboundAddressClass.Private, "et privat net (test)"),

        // IPv6
        (IPNetwork.Parse("::/128"), OutboundAddressClass.Blocked, "den uspecificerede adresse"),
        (IPNetwork.Parse("::1/128"), OutboundAddressClass.Loopback, "loopback"),
        (IPNetwork.Parse("fe80::/10"), OutboundAddressClass.Blocked, "link-local"),
        (IPNetwork.Parse("ff00::/8"), OutboundAddressClass.Blocked, "multicast"),
        (IPNetwork.Parse("fec0::/10"), OutboundAddressClass.Private, "et privat net (site-local)"),
        (IPNetwork.Parse("fc00::/7"), OutboundAddressClass.Private, "et privat net (ULA)")
    ];

    private static readonly IPNetwork Nat64 = IPNetwork.Parse("64:ff9b::/96");
    private static readonly IPNetwork SixToFour = IPNetwork.Parse("2002::/16");
    private static readonly IPNetwork Ipv4Compatible = IPNetwork.Parse("::/96");

    public static (OutboundAddressClass Class, string Label) Classify(IPAddress address)
    {
        var normalized = Normalize(address);
        foreach (var (network, addressClass, label) in Ranges)
        {
            if (network.Contains(normalized))
            {
                return (addressClass, label);
            }
        }

        return (OutboundAddressClass.Public, "en offentlig adresse");
    }

    /// <summary>Pakker en IPv4-adresse ud af IPv6 (mapped, compatible, NAT64 og 6to4). Andre adresser returneres uændret.</summary>
    public static IPAddress Normalize(IPAddress address)
    {
        if (address.AddressFamily != AddressFamily.InterNetworkV6)
        {
            return address;
        }

        if (address.IsIPv4MappedToIPv6)
        {
            return address.MapToIPv4();
        }

        var bytes = address.GetAddressBytes();
        if (Nat64.Contains(address))
        {
            return new IPAddress(bytes[12..16]);
        }

        if (SixToFour.Contains(address))
        {
            return new IPAddress(bytes[2..6]);
        }

        // ::a.b.c.d (forældet). :: og ::1 er IPv6-adresser og klassificeres som sådan.
        if (Ipv4Compatible.Contains(address) && !address.Equals(IPAddress.IPv6Any) && !address.Equals(IPAddress.IPv6Loopback))
        {
            return new IPAddress(bytes[12..16]);
        }

        return address;
    }
}
