using System.Globalization;
using System.Net;
using System.Net.Sockets;

namespace keymaster.Infrastructure.Outbound;

/// <summary>
/// Værten i en tilladt destination: et værtsnavn, *.domæne, en IP-adresse eller et net (CIDR).
/// Teksten normaliseres (små bogstaver, punycode, net-adressen i et CIDR), så den gemmes ens.
/// </summary>
public sealed class DestinationPattern
{
    public const int MinIPv4Prefix = 8;
    public const int MinIPv6Prefix = 7;
    private static readonly IdnMapping Idn = new();

    private DestinationPattern(DestinationPatternKind kind, string value, IPAddress? address = null, IPNetwork? network = null)
    {
        Kind = kind;
        Value = value;
        Address = address;
        Network = network;
    }

    public DestinationPatternKind Kind { get; }

    /// <summary>Den normaliserede tekst, som gemmes og vises.</summary>
    public string Value { get; }

    private IPAddress? Address { get; }

    private IPNetwork? Network { get; }

    public override string ToString() => Value;

    public static bool TryParse(string? text, out DestinationPattern? pattern, out string? error)
    {
        pattern = null;
        error = null;
        var value = (text ?? string.Empty).Trim().ToLowerInvariant().TrimEnd('.');
        if (value.Length == 0)
        {
            error = "Skriv et værtsnavn, en IP-adresse eller et net.";
            return false;
        }

        if (value.Contains('/'))
        {
            return TryParseNetwork(value, out pattern, out error);
        }

        if (IPAddress.TryParse(value.Trim('[', ']'), out var address))
        {
            address = OutboundAddress.Normalize(address);
            var (addressClass, label) = OutboundAddress.Classify(address);
            if (addressClass == OutboundAddressClass.Blocked)
            {
                error = $"{address} er {label} og altid blokeret. Den kan ikke tillades.";
                return false;
            }

            pattern = new DestinationPattern(DestinationPatternKind.Address, address.ToString(), address: address);
            return true;
        }

        var isWildcard = value.StartsWith("*.", StringComparison.Ordinal);
        var hostName = isWildcard ? value[2..] : value;
        if (!TryNormalizeHostName(hostName, out var normalized))
        {
            error = "Skriv et gyldigt værtsnavn (fx api.example.com eller *.example.com), en IP-adresse eller et net (fx 192.168.1.0/24).";
            return false;
        }

        pattern = isWildcard
            ? new DestinationPattern(DestinationPatternKind.Wildcard, "*." + normalized)
            : new DestinationPattern(DestinationPatternKind.Host, normalized);
        return true;
    }

    /// <summary>Om mønsteret dækker den forespurgte vært (normaliseret) og den adresse, den slås op til.</summary>
    public bool Matches(string host, IPAddress address) => Kind switch
    {
        DestinationPatternKind.Host => string.Equals(Value, NormalizeRequestHost(host), StringComparison.Ordinal),
        DestinationPatternKind.Wildcard => NormalizeRequestHost(host).EndsWith(Value[1..], StringComparison.Ordinal),
        DestinationPatternKind.Address => Address!.Equals(OutboundAddress.Normalize(address)),
        DestinationPatternKind.Network => Network!.Value.Contains(OutboundAddress.Normalize(address)),
        _ => false
    };

    /// <summary>Værten fra en URL eller en forbindelse: små bogstaver, uden klammer og uden afsluttende punktum.</summary>
    public static string NormalizeRequestHost(string host) => host.Trim().Trim('[', ']').TrimEnd('.').ToLowerInvariant();

    private static bool TryParseNetwork(string value, out DestinationPattern? pattern, out string? error)
    {
        pattern = null;
        error = null;
        var parts = value.Split('/');
        if (parts.Length != 2 || !IPAddress.TryParse(parts[0], out var address) ||
            !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var prefix))
        {
            error = "Skriv nettet som adresse/præfiks, fx 192.168.1.0/24 eller fd00::/8.";
            return false;
        }

        var isIPv4 = address.AddressFamily == AddressFamily.InterNetwork;
        var maxPrefix = isIPv4 ? 32 : 128;
        var minPrefix = isIPv4 ? MinIPv4Prefix : MinIPv6Prefix;
        if (prefix > maxPrefix)
        {
            error = $"Præfikset skal være højst /{maxPrefix}.";
            return false;
        }

        if (prefix < minPrefix)
        {
            error = $"Nettet er for bredt. Præfikset skal være mindst /{minPrefix} for {(isIPv4 ? "IPv4" : "IPv6")}.";
            return false;
        }

        var networkAddress = Mask(address, prefix);
        var (addressClass, label) = OutboundAddress.Classify(networkAddress);
        if (addressClass == OutboundAddressClass.Blocked)
        {
            error = $"{networkAddress}/{prefix} er {label} og altid blokeret. Det kan ikke tillades.";
            return false;
        }

        var network = new IPNetwork(networkAddress, prefix);
        pattern = new DestinationPattern(DestinationPatternKind.Network, network.ToString(), network: network);
        return true;
    }

    private static IPAddress Mask(IPAddress address, int prefix)
    {
        var bytes = address.GetAddressBytes();
        for (var i = 0; i < bytes.Length; i++)
        {
            var bits = Math.Clamp(prefix - (i * 8), 0, 8);
            bytes[i] &= (byte)(0xFF << (8 - bits));
        }

        return new IPAddress(bytes);
    }

    private static bool TryNormalizeHostName(string value, out string normalized)
    {
        normalized = string.Empty;
        try
        {
            normalized = Idn.GetAscii(value).ToLowerInvariant();
        }
        catch (ArgumentException)
        {
            return false;
        }

        return normalized.Length <= 253 && Uri.CheckHostName(normalized) == UriHostNameType.Dns;
    }
}
