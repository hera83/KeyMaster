using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace keymaster.Infrastructure.Security;

/// <summary>
/// Reverse proxy foran KeyMaster (sektionen ReverseProxy), fx i Docker, hvor proxyen afslutter https.
/// KeyMaster bruger kun X-Forwarded-For og X-Forwarded-Proto fra de proxyer og net, der står her. Er intet sat, bruges
/// forwarded headers slet ikke, og KeyMaster ser forbindelsens egen adresse og skema (IIS og Kestrel direkte).
/// </summary>
public class ReverseProxySettings
{
    public const string KnownProxiesSetting = "ReverseProxy:KnownProxies";
    public const string KnownNetworksSetting = "ReverseProxy:KnownNetworks";

    private ReverseProxySettings(IReadOnlyList<IPAddress> knownProxies, IReadOnlyList<System.Net.IPNetwork> knownNetworks)
    {
        KnownProxies = knownProxies;
        KnownNetworks = knownNetworks;
    }

    /// <summary>Proxyernes IP-adresser.</summary>
    public IReadOnlyList<IPAddress> KnownProxies { get; }

    /// <summary>Net (CIDR), som proxyerne ligger i, fx Dockers net 172.16.0.0/12.</summary>
    public IReadOnlyList<System.Net.IPNetwork> KnownNetworks { get; }

    /// <summary>Forwarded headers bruges kun, når mindst én proxy eller ét net er sat.</summary>
    public bool IsEnabled => KnownProxies.Count > 0 || KnownNetworks.Count > 0;

    /// <summary>Proxyerne og nettene som tekst til loggen ved opstart.</summary>
    public string Describe() => string.Join(", ", KnownProxies.Select(x => x.ToString()).Concat(KnownNetworks.Select(x => x.ToString())));

    /// <summary>Læser indstillingerne. En ugyldig værdi stopper opstarten med indstillingens navn.</summary>
    public static ReverseProxySettings From(IConfiguration configuration)
    {
        var proxies = Read(configuration, KnownProxiesSetting)
            .Select(value => IPAddress.TryParse(value, out var address)
                ? Normalize(address)
                : throw new InvalidOperationException(
                    $"{KnownProxiesSetting} indeholder '{value}', som ikke er en IP-adresse. Skriv proxyernes IP-adresser adskilt af komma, " +
                    $"og brug {KnownNetworksSetting} til net (fx 172.16.0.0/12)."))
            .Distinct()
            .ToList();

        var networks = Read(configuration, KnownNetworksSetting)
            .Select(value => System.Net.IPNetwork.TryParse(value, out var network)
                ? network
                : throw new InvalidOperationException(
                    $"{KnownNetworksSetting} indeholder '{value}', som ikke er et net i CIDR-form (adresse/præfiks). Skriv fx " +
                    "172.16.0.0/12 eller 10.0.0.5/32, adskilt af komma."))
            .Distinct()
            .ToList();

        return new ReverseProxySettings(proxies, networks);
    }

    /// <summary>
    /// Kun X-Forwarded-For og X-Forwarded-Proto, kun fra de angivne proxyer og net (standardens loopback fjernes) og kun den sidste
    /// adresse i X-Forwarded-For, som den kendte proxy selv har tilføjet. X-Forwarded-Host bruges ikke.
    /// </summary>
    public void ApplyTo(ForwardedHeadersOptions options)
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.ForwardLimit = 1;
        options.KnownProxies.Clear();
        options.KnownIPNetworks.Clear();
        foreach (var proxy in KnownProxies)
        {
            options.KnownProxies.Add(proxy);
        }

        foreach (var network in KnownNetworks)
        {
            options.KnownIPNetworks.Add(network);
        }
    }

    /// <summary>Én tekst adskilt af komma, semikolon eller mellemrum (fx en miljøvariabel) eller en liste (ReverseProxy:KnownProxies:0, :1 …).</summary>
    private static IEnumerable<string> Read(IConfiguration configuration, string setting)
    {
        var section = configuration.GetSection(setting);
        return section.GetChildren().Select(x => x.Value).Append(section.Value)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .SelectMany(x => x!.Split([',', ';', ' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }

    // En IPv4-adresse skrevet som ::ffff:a.b.c.d gemmes som IPv4. ForwardedHeadersMiddleware sammenligner selv begge former.
    private static IPAddress Normalize(IPAddress address) => address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
}
