using keymaster.Data.Models;

namespace keymaster.Infrastructure.Outbound;

/// <summary>
/// De navngivne HttpClients til udgående kald. Al trafik til services går gennem dem og aldrig gennem en almindelig
/// HttpClient: hent dem med IHttpClientFactory.CreateClient(OutboundClients.&lt;Navn&gt;). Hvert formål har sin egen klient,
/// så egress er adskilt (KeyController, overvågning og dokumentation).
/// Grænsen for svarets størrelse gælder kun, når svaret buffres (standard i SendAsync, GetStringAsync og ReadFromJsonAsync).
/// Med HttpCompletionOption.ResponseHeadersRead skal kalderen selv begrænse, hvor meget der læses.
/// </summary>
public static class OutboundClients
{
    public const string KeyController = "KeyController";
    public const string Monitor = "Monitor";
    public const string Docs = "Docs";

    public static IReadOnlyList<OutboundClientOptions> All { get; } =
    [
        new(KeyController, OutboundPurpose.KeyController, TimeSpan.FromSeconds(30), 1024 * 1024),
        new(Monitor, OutboundPurpose.Monitor, TimeSpan.FromSeconds(15), 1024 * 1024),
        new(Docs, OutboundPurpose.Docs, TimeSpan.FromSeconds(30), 10 * 1024 * 1024)
    ];

    public static string NameFor(OutboundPurpose purpose) => All.Single(x => x.Purpose == purpose).Name;
}
