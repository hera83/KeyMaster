using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using keymaster.Data.Models;

namespace keymaster.Infrastructure.Outbound;

/// <summary>
/// Læser en services TLS-certifikat under en normal, valideret TLS-forhandling uden at sende et HTTP-kald.
/// Adressen kontrolleres med OutboundPolicy (samme regler og samme DNS-beskyttelse som ConnectCallback), og der forbindes
/// kun til de tilladte adresser. Valideringen slås aldrig fra: callback'en gemmer kun certifikatets oplysninger og
/// returnerer true, præcis når valideringen ingen fejl har. En ny forbindelse pr. kald, så certifikatet altid læses frisk.
/// </summary>
public class OutboundTlsInspector(OutboundPolicy policy)
{
    /// <summary>
    /// Forbinder til adressens vært og port med https og returnerer certifikatets oplysninger, også når det er ugyldigt
    /// (Errors er da ikke None). Kaster OutboundBlockedException, når adressen er blokeret, HttpRequestException med
    /// NameResolutionError ved DNS-fejl, SocketException, når forbindelsen fejler, og OperationCanceledException ved timeout.
    /// AuthenticationException kastes kun, når serveren ikke sendte et certifikat.
    /// </summary>
    public async Task<OutboundTlsInspection> InspectAsync(Uri url, OutboundPurpose purpose, TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        if (!string.Equals(url.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("TLS-kontrollen kræver en https-adresse.", nameof(url));
        }

        var error = OutboundUrl.Validate(url);
        if (error is not null)
        {
            throw new OutboundBlockedException(url.IsAbsoluteUri ? OutboundUrl.Origin(url) : url.ToString(), error);
        }

        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(timeout);
        var token = timeoutSource.Token;

        var addresses = await policy.AuthorizeConnectionAsync(url.IdnHost, url.Port, Uri.UriSchemeHttps, purpose, token);
        await using var network = await OutboundHttpHandlerFactory.ConnectToAsync(addresses, url.Port, token);

        DateTime? notAfter = null;
        string subject = string.Empty, issuer = string.Empty;
        var errors = SslPolicyErrors.None;

        await using var ssl = new SslStream(network, leaveInnerStreamOpen: false);
        var options = new SslClientAuthenticationOptions
        {
            TargetHost = url.IdnHost,
            CertificateRevocationCheckMode = X509RevocationMode.NoCheck,
            RemoteCertificateValidationCallback = (_, certificate, _, sslPolicyErrors) =>
            {
                if (certificate is X509Certificate2 x509)
                {
                    notAfter = x509.NotAfter.ToUniversalTime();
                    subject = x509.Subject;
                    issuer = x509.Issuer;
                }

                errors = sslPolicyErrors;

                // Kun et gyldigt certifikat godkendes. Callback'en ændrer aldrig valideringens resultat.
                return sslPolicyErrors == SslPolicyErrors.None;
            }
        };

        try
        {
            await ssl.AuthenticateAsClientAsync(options, token);
        }
        catch (AuthenticationException) when (notAfter is not null)
        {
            // Certifikatet er ugyldigt. Oplysningerne og fejlene er gemt ovenfor.
        }

        if (notAfter is null)
        {
            throw new AuthenticationException("Serveren sendte intet certifikat.");
        }

        return new OutboundTlsInspection(notAfter.Value, subject, issuer, errors,
            errors == SslPolicyErrors.None ? ssl.SslProtocol.ToString() : null);
    }
}
