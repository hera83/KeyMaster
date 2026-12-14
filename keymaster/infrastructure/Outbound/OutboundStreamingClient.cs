namespace keymaster.Infrastructure.Outbound;

/// <summary>
/// En HttpClient til protokoller, der læser svaret som en strøm, fx MCP over Streamable HTTP med server-sent events.
/// Den bruger den navngivne klients handlere fra IHttpMessageHandlerFactory (OutboundPolicyHandler og den primære handler
/// med ConnectCallback), så alle regler for udgående kald gælder præcis som i CreateClient. Derudover begrænser den, hvor
/// mange bytes der læses fra hvert svar, også når svaret læses som en strøm (det gør MaxResponseContentBufferSize ikke).
/// Dispose frigiver ikke handlerne. De ejes af IHttpClientFactory.
/// </summary>
public sealed class OutboundStreamingClient : IDisposable
{
    private readonly ResponseSizeLimitHandler limiter;

    private OutboundStreamingClient(ResponseSizeLimitHandler limiter, TimeSpan timeout, long maxResponseBytes)
    {
        this.limiter = limiter;
        MaxResponseBytes = maxResponseBytes;
        Client = new HttpClient(limiter, disposeHandler: false) { Timeout = timeout };
    }

    public HttpClient Client { get; }

    public long MaxResponseBytes { get; }

    /// <summary>True, når et svar var større end MaxResponseBytes. Læsningen blev stoppet ved grænsen.</summary>
    public bool LimitExceeded => limiter.Exceeded;

    /// <summary>Opretter klienten ud fra en af OutboundClients' navngivne klienter. Timeout er højst klientens egen.</summary>
    public static OutboundStreamingClient Create(IHttpMessageHandlerFactory handlerFactory, string name, TimeSpan timeout)
    {
        var options = OutboundClients.All.Single(x => x.Name == name);
        var handler = new ResponseSizeLimitHandler(options.MaxResponseBytes) { InnerHandler = handlerFactory.CreateHandler(name) };
        return new OutboundStreamingClient(handler, timeout < options.Timeout ? timeout : options.Timeout, options.MaxResponseBytes);
    }

    public void Dispose() => Client.Dispose();

    /// <summary>
    /// Lægger en grænse på hvert svars indhold. Handlerne under den ejes af IHttpClientFactory: HttpClient oprettes med
    /// disposeHandler: false, så hverken denne handler eller dens InnerHandler frigives af klienten.
    /// </summary>
    private sealed class ResponseSizeLimitHandler(long maxBytes) : DelegatingHandler
    {
        private int exceeded;

        public bool Exceeded => Volatile.Read(ref exceeded) == 1;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = await base.SendAsync(request, cancellationToken);
            if (response.Content.Headers.ContentLength > maxBytes)
            {
                response.Dispose();
                throw Exceed(request.RequestUri);
            }

            var original = response.Content;
            var stream = await original.ReadAsStreamAsync(cancellationToken);
            var limited = new StreamContent(new LimitedStream(stream, original, maxBytes, () => Exceed(request.RequestUri)));
            foreach (var header in original.Headers)
            {
                limited.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }

            response.Content = limited;
            return response;
        }

        private OutboundResponseTooLargeException Exceed(Uri? uri)
        {
            Volatile.Write(ref exceeded, 1);
            return new OutboundResponseTooLargeException(uri is null ? "servicen" : OutboundUrl.Origin(uri), maxBytes);
        }
    }

    private sealed class LimitedStream(Stream inner, HttpContent owner, long maxBytes, Func<Exception> exceed) : Stream
    {
        private long read;

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => read; set => throw new NotSupportedException(); }

        public override int Read(byte[] buffer, int offset, int count) => Count(inner.Read(buffer, offset, count));

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            Count(await inner.ReadAsync(buffer, cancellationToken));

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

        private int Count(int bytes)
        {
            read += bytes;
            if (read > maxBytes)
            {
                throw exceed();
            }

            return bytes;
        }

        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                inner.Dispose();
                owner.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
