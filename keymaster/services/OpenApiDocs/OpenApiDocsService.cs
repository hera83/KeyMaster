using System.Buffers;
using System.Diagnostics;
using System.Globalization;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using keymaster.Extensions;
using keymaster.Infrastructure.Outbound;
using keymaster.Services.OpenApiDocs.Dtos.Documents;
using keymaster.Services.OpenApiDocs.Interfaces;

namespace keymaster.Services.OpenApiDocs;

/// <summary>
/// Henter OpenAPI-dokumenter gennem OutboundClients.Docs, så tilladte destinationer, DNS-beskyttelse, ingen omdirigeringer
/// og certifikatvalidering altid gælder. Svaret læses som stream med en grænse for størrelse og tid, og intet sendes med
/// (ingen nøgle). Dokumentet og alle fejltekster redigeres med SecretRedactor, før de forlader servicen.
/// </summary>
public class OpenApiDocsService(IHttpClientFactory httpClientFactory) : IOpenApiDocsService
{
    public async Task<FetchOpenApiResultDto> FetchAsync(FetchOpenApiRequestDto request, CancellationToken cancellationToken = default)
    {
        using var client = httpClientFactory.CreateClient(OutboundClients.Docs);
        var timeout = request.Timeout > TimeSpan.Zero && request.Timeout < client.Timeout ? request.Timeout : client.Timeout;
        var maxBytes = request.MaxBytes > 0 && request.MaxBytes < client.MaxResponseContentBufferSize
            ? request.MaxBytes
            : client.MaxResponseContentBufferSize;
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(timeout);

        using var message = new HttpRequestMessage(HttpMethod.Get, request.Url);
        message.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        message.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.oai.openapi+json"));
        message.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("*/*", 0.1));

        var started = Stopwatch.GetTimestamp();
        TimeSpan Elapsed() => Stopwatch.GetElapsedTime(started);
        var origin = OutboundUrl.Origin(request.Url);

        try
        {
            using var response = await client.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, timeoutSource.Token);
            var statusCode = (int)response.StatusCode;
            if (!response.IsSuccessStatusCode)
            {
                return Fail(OpenApiFetchOutcome.HttpError,
                    $"{origin} svarede {statusCode} {response.ReasonPhrase} på {request.Url.AbsolutePath}.", Elapsed(), statusCode);
            }

            if (response.Content.Headers.ContentLength > maxBytes)
            {
                return Fail(OpenApiFetchOutcome.TooLarge, TooLargeText(maxBytes), Elapsed(), statusCode);
            }

            await using var stream = await response.Content.ReadAsStreamAsync(timeoutSource.Token);
            var bytes = await ReadLimitedAsync(stream, maxBytes, timeoutSource.Token);
            if (bytes is null)
            {
                return Fail(OpenApiFetchOutcome.TooLarge, TooLargeText(maxBytes), Elapsed(), statusCode);
            }

            var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
            var content = SecretRedactor.Redact(Decode(bytes));
            var document = OpenApiDocumentParser.Parse(content, out var error);
            if (document is null)
            {
                return Fail(OpenApiFetchOutcome.InvalidDocument, error, Elapsed(), statusCode);
            }

            return new FetchOpenApiResultDto
            {
                Outcome = OpenApiFetchOutcome.Fetched,
                StatusCode = statusCode,
                Content = content,
                Sha256 = hash,
                SizeBytes = bytes.Length,
                Document = document,
                Duration = Elapsed()
            };
        }
        catch (OutboundRedirectException ex)
        {
            return Fail(OpenApiFetchOutcome.Redirect, ex.Reason, Elapsed(), ex.StatusCode);
        }
        catch (OutboundBlockedException ex)
        {
            return Fail(OpenApiFetchOutcome.Blocked, $"KeyMaster blokerede kaldet: {ex.Reason}", Elapsed());
        }
        catch (HttpRequestException ex) when (FindBlocked(ex) is { } blocked)
        {
            return Fail(OpenApiFetchOutcome.Blocked, $"KeyMaster blokerede kaldet: {blocked.Reason}", Elapsed());
        }
        catch (HttpRequestException ex)
        {
            var detail = Innermost(ex).Message;
            return ex.HttpRequestError switch
            {
                HttpRequestError.NameResolutionError => Fail(OpenApiFetchOutcome.DnsFailure, ex.Message, Elapsed()),
                HttpRequestError.SecureConnectionError => Fail(OpenApiFetchOutcome.TlsFailure, $"TLS-forhandlingen med {origin} mislykkedes: {detail}", Elapsed()),
                _ => Fail(OpenApiFetchOutcome.ConnectionFailed, $"Kunne ikke hente dokumentet fra {origin}: {detail}", Elapsed())
            };
        }
        catch (IOException ex)
        {
            return Fail(OpenApiFetchOutcome.ConnectionFailed, $"Forbindelsen til {origin} blev afbrudt: {ex.Message}", Elapsed());
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Fail(OpenApiFetchOutcome.Timeout, $"{origin} sendte ikke dokumentet inden for {timeout.TotalSeconds:0} sekunder.", Elapsed());
        }
    }

    // Læser højst maxBytes. Null, når der er mere.
    private static async Task<byte[]?> ReadLimitedAsync(Stream stream, long maxBytes, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = ArrayPool<byte>.Shared.Rent(81920);
        try
        {
            int read;
            while ((read = await stream.ReadAsync(chunk, cancellationToken)) > 0)
            {
                if (buffer.Length + read > maxBytes)
                {
                    return null;
                }

                buffer.Write(chunk, 0, read);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(chunk);
        }

        return buffer.ToArray();
    }

    private static string Decode(byte[] bytes)
    {
        var span = bytes.AsSpan();
        if (span.StartsWith(Encoding.UTF8.Preamble))
        {
            span = span[Encoding.UTF8.Preamble.Length..];
        }

        return Encoding.UTF8.GetString(span);
    }

    private static string TooLargeText(long maxBytes) => maxBytes >= 1024 * 1024
        ? string.Create(CultureInfo.GetCultureInfo("da-DK"), $"Dokumentet er større end {maxBytes / (1024 * 1024.0):0.#} MB og blev ikke hentet.")
        : string.Create(CultureInfo.GetCultureInfo("da-DK"), $"Dokumentet er større end {maxBytes / 1024.0:0.#} KB og blev ikke hentet.");

    private static FetchOpenApiResultDto Fail(OpenApiFetchOutcome outcome, string message, TimeSpan duration, int? statusCode = null) =>
        new() { Outcome = outcome, Message = SecretRedactor.Redact(message), Duration = duration, StatusCode = statusCode };

    private static OutboundBlockedException? FindBlocked(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is OutboundBlockedException blocked)
            {
                return blocked;
            }
        }

        return null;
    }

    private static Exception Innermost(Exception exception)
    {
        var current = exception;
        while (current.InnerException is not null)
        {
            current = current.InnerException;
        }

        return current;
    }
}
