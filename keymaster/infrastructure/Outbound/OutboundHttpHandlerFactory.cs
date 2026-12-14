using System.Net;
using System.Net.Sockets;
using keymaster.Data.Models;

namespace keymaster.Infrastructure.Outbound;

/// <summary>
/// Den primære handler til de udgående HttpClients. Den slår værten op og kontrollerer hver adresse med OutboundPolicy,
/// når en forbindelse åbnes, og forbinder kun til de kontrollerede adresser (beskytter mod DNS rebinding).
/// Ingen proxy, ingen cookies, ingen automatiske omdirigeringer og ingen credentials. Certifikatet valideres altid:
/// SslOptions.RemoteCertificateValidationCallback må aldrig sættes.
/// </summary>
public static class OutboundHttpHandlerFactory
{
    public static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(10);
    public static readonly TimeSpan PooledConnectionLifetime = TimeSpan.FromMinutes(2);

    public static SocketsHttpHandler Create(OutboundPolicy policy, OutboundPurpose purpose) => new()
    {
        AllowAutoRedirect = false,
        UseProxy = false,
        UseCookies = false,
        Credentials = null,
        PreAuthenticate = false,
        AutomaticDecompression = DecompressionMethods.None,
        ConnectTimeout = ConnectTimeout,
        PooledConnectionLifetime = PooledConnectionLifetime,
        MaxResponseHeadersLength = 64,
        ConnectCallback = (context, cancellationToken) => ConnectAsync(policy, purpose, context, cancellationToken)
    };

    private static async ValueTask<Stream> ConnectAsync(
        OutboundPolicy policy, OutboundPurpose purpose, SocketsHttpConnectionContext context, CancellationToken cancellationToken)
    {
        var scheme = context.InitialRequestMessage.RequestUri?.Scheme ?? Uri.UriSchemeHttps;
        var addresses = await policy.AuthorizeConnectionAsync(context.DnsEndPoint.Host, context.DnsEndPoint.Port, scheme, purpose, cancellationToken);
        return await ConnectToAsync(addresses, context.DnsEndPoint.Port, cancellationToken);
    }

    /// <summary>Forbinder til den første af de kontrollerede adresser, der svarer. Bruges også af OutboundTlsInspector.</summary>
    internal static async Task<NetworkStream> ConnectToAsync(IReadOnlyList<IPAddress> addresses, int port, CancellationToken cancellationToken)
    {
        SocketException? lastError = null;
        foreach (var address in addresses)
        {
            var socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            try
            {
                await socket.ConnectAsync(new IPEndPoint(address, port), cancellationToken);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch (SocketException ex)
            {
                socket.Dispose();
                lastError = ex;
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }

        throw lastError ?? new SocketException((int)SocketError.HostUnreachable);
    }
}
