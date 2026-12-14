using keymaster.Services.HttpMonitor.Dtos.Probes;

namespace keymaster.Services.HttpMonitor.Interfaces;

/// <summary>
/// HTTP- og TLS-kontroller af services' REST-grænseflader. Bruger kun den udgående klient OutboundClients.Monitor og
/// OutboundTlsInspector, så SSRF-reglerne altid gælder. Fjerne fejl returneres som et klassificeret resultat og kastes ikke.
/// </summary>
public interface IHttpMonitorService
{
    /// <summary>GET på adressen. Læser kun svarets headers (statuskode og version), aldrig indholdet.</summary>
    Task<HttpProbeResultDto> GetAsync(HttpProbeRequest request, CancellationToken cancellationToken = default);

    /// <summary>Læser certifikatet på https-adressens vært og port under en normal, valideret TLS-forhandling.</summary>
    Task<TlsProbeResultDto> InspectCertificateAsync(Uri url, TimeSpan timeout, CancellationToken cancellationToken = default);
}
