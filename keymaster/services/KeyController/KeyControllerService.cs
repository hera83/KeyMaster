using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using keymaster.Extensions;
using keymaster.Infrastructure.Outbound;
using keymaster.Services.KeyController.Dtos.Errors;
using keymaster.Services.KeyController.Dtos.Keys;
using keymaster.Services.KeyController.Interfaces;

namespace keymaster.Services.KeyController;

/// <summary>
/// Adapteren til KeyController-standarden (Standard v1). Bruger kun den udgående klient OutboundClients.KeyController,
/// så SSRF-reglerne, timeout og grænsen for svarets størrelse altid gælder. Master Key sendes kun i headeren x-api-key.
/// Alle fjerne fejl klassificeres (KeyControllerOutcome), og alle tekster fra servicen redigeres med SecretRedactor.
/// </summary>
public class KeyControllerService(IHttpClientFactory httpClientFactory) : IKeyControllerService
{
    public const string ApiKeyHeader = "x-api-key";
    private const int MaxDetailLength = 300;

    private static readonly long MaxResponseBytes = OutboundClients.All.Single(x => x.Name == OutboundClients.KeyController).MaxResponseBytes;

    // Standardens wire-format er camelCase. Null i et felt, der ikke må være null, er et ugyldigt svar.
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { RespectNullableAnnotations = true };

    public async Task<KeyControllerResult<int>> ValidateAsync(KeyControllerConnection connection, CancellationToken cancellationToken = default)
    {
        var snapshot = await GetSnapshotAsync(connection, cancellationToken);
        return snapshot.IsSuccess
            ? KeyControllerResult<int>.Succeeded(snapshot.Value!.Count, snapshot.StatusCode!.Value, snapshot.Duration)
            : KeyControllerResult<int>.From(snapshot);
    }

    public async Task<KeyControllerResult<List<KeyDto>>> GetSnapshotAsync(KeyControllerConnection connection, CancellationToken cancellationToken = default)
    {
        var result = await SendAsync<List<KeyDto>>(connection, HttpMethod.Get, "GetAll", null, null, mutation: false, cancellationToken);
        if (!result.IsSuccess)
        {
            return result;
        }

        var error = FindSnapshotError(result.Value!);
        return error is null
            ? result
            : KeyControllerResult<List<KeyDto>>.From(KeyControllerResult.Failed(KeyControllerOutcome.InvalidResponse, error, result.StatusCode, result.Duration));
    }

    public Task<KeyControllerResult<KeyDto>> GetKeyAsync(KeyControllerConnection connection, Guid id, CancellationToken cancellationToken = default) =>
        SendAsync<KeyDto>(connection, HttpMethod.Get, "GetById", id, null, mutation: false, cancellationToken);

    public Task<KeyControllerResult<IssuedKeyResponseDto>> CreateKeyAsync(
        KeyControllerConnection connection, CreateKeyRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<IssuedKeyResponseDto>(connection, HttpMethod.Post, "Create", null, request, mutation: true, cancellationToken);

    public Task<KeyControllerResult<KeyDto>> UpdateKeyAsync(
        KeyControllerConnection connection, Guid id, UpdateKeyRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<KeyDto>(connection, HttpMethod.Put, "Update", id, request, mutation: false, cancellationToken);

    public async Task<KeyControllerResult> DeleteKeyAsync(KeyControllerConnection connection, Guid id, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(connection, HttpMethod.Delete, "Delete", id, null, mutation: false, cancellationToken);

    public Task<KeyControllerResult<IssuedKeyResponseDto>> RolloverKeyAsync(
        KeyControllerConnection connection, Guid id, CancellationToken cancellationToken = default) =>
        SendAsync<IssuedKeyResponseDto>(connection, HttpMethod.Post, "Rollover", id, null, mutation: true, cancellationToken);

    /// <summary>
    /// Sender ét kald og klassificerer udfaldet. TResponse = object betyder, at svaret ikke har en body (Delete).
    /// mutation = true (Create og Rollover): kan handlingen være udført, uden at KeyMaster fik svaret (timeout, afbrudt svar,
    /// 500, 502 og 504), er udfaldet UnknownOutcome, så kaldet aldrig gentages automatisk.
    /// </summary>
    private async Task<KeyControllerResult<TResponse>> SendAsync<TResponse>(
        KeyControllerConnection connection, HttpMethod method, string operation, Guid? id, object? body, bool mutation,
        CancellationToken cancellationToken)
    {
        var uri = OperationUri(connection.BaseUrl, id is null ? operation : $"{operation}/{id}");
        using var client = httpClientFactory.CreateClient(OutboundClients.KeyController);
        var timeout = connection.Timeout ?? client.Timeout;

        // Timeout dækker både svarets headers og body. HttpClient.Timeout dækker kun headers, når body læses selv.
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(timeout);

        using var request = new HttpRequestMessage(method, uri);
        request.Headers.Add(ApiKeyHeader, connection.MasterKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType(), options: JsonOptions);
        }

        var started = Stopwatch.GetTimestamp();
        TimeSpan Elapsed() => Stopwatch.GetElapsedTime(started);

        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeoutSource.Token);
        }
        catch (OutboundRedirectException ex)
        {
            // Servicen har modtaget anmodningen og svaret med en omdirigering, som KeyMaster ikke følger.
            var message = $"{Authority(uri)} svarede med en omdirigering ({ex.StatusCode}), som KeyMaster ikke følger.";
            return mutation
                ? Fail<TResponse>(KeyControllerOutcome.UnknownOutcome, UnknownText(operation, message), ex.StatusCode, Elapsed())
                : Fail<TResponse>(KeyControllerOutcome.UnexpectedStatus, message, ex.StatusCode, Elapsed());
        }
        catch (OutboundBlockedException ex)
        {
            return Fail<TResponse>(KeyControllerOutcome.Blocked, $"KeyMaster blokerede kaldet: {ex.Reason}", null, Elapsed());
        }
        catch (HttpRequestException ex) when (FindBlocked(ex) is { } blocked)
        {
            return Fail<TResponse>(KeyControllerOutcome.Blocked, $"KeyMaster blokerede kaldet: {blocked.Reason}", null, Elapsed());
        }
        catch (HttpRequestException ex)
        {
            var message = $"Kunne ikke forbinde til {Authority(uri)}: {Innermost(ex).Message}";
            return mutation && !NotSent(ex)
                ? Fail<TResponse>(KeyControllerOutcome.UnknownOutcome, UnknownText(operation, message), null, Elapsed())
                : Fail<TResponse>(KeyControllerOutcome.TransportError, message, null, Elapsed());
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            var message = $"{Authority(uri)} svarede ikke inden for {timeout.TotalSeconds:0} sekunder.";
            return mutation
                ? Fail<TResponse>(KeyControllerOutcome.UnknownOutcome, UnknownText(operation, message), null, Elapsed())
                : Fail<TResponse>(KeyControllerOutcome.Timeout, message, null, Elapsed());
        }

        using (response)
        {
            var status = (int)response.StatusCode;
            string payload;
            try
            {
                payload = await ReadBodyAsync(response, timeoutSource.Token);
            }
            catch (Exception ex) when (ex is HttpRequestException or IOException or InvalidDataException ||
                                       (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested))
            {
                var message = ex switch
                {
                    InvalidDataException => $"Svaret fra {operation} er større end {MaxResponseBytes / 1024} KB.",
                    OperationCanceledException => $"Svaret fra {operation} blev ikke læst færdigt inden for {timeout.TotalSeconds:0} sekunder.",
                    _ => $"Svaret fra {operation} blev afbrudt, før det var læst helt: {Innermost(ex).Message}"
                };
                return mutation && response.IsSuccessStatusCode
                    ? Fail<TResponse>(KeyControllerOutcome.UnknownOutcome, UnknownText(operation, message), status, Elapsed())
                    : Fail<TResponse>(KeyControllerOutcome.InvalidResponse, message, status, Elapsed());
            }

            if (!response.IsSuccessStatusCode)
            {
                var (outcome, message) = Classify(response, operation, payload);
                return mutation && status is 500 or 502 or 504
                    ? Fail<TResponse>(KeyControllerOutcome.UnknownOutcome, UnknownText(operation, message), status, Elapsed())
                    : Fail<TResponse>(outcome, message, status, Elapsed());
            }

            if (typeof(TResponse) == typeof(object))
            {
                return KeyControllerResult<TResponse>.Succeeded(default!, status, Elapsed());
            }

            try
            {
                var value = JsonSerializer.Deserialize<TResponse>(payload, JsonOptions)
                    ?? throw new JsonException("Svaret var tomt.");
                if (value is IssuedKeyResponseDto { Key: null })
                {
                    throw new JsonException("Feltet key mangler.");
                }

                return KeyControllerResult<TResponse>.Succeeded(value, status, Elapsed());
            }
            catch (JsonException ex)
            {
                var message = $"Svaret fra {operation} kunne ikke læses som {Describe(typeof(TResponse))}: {ex.Message}";
                return mutation
                    ? Fail<TResponse>(KeyControllerOutcome.UnknownOutcome, UnknownText(operation, message), status, Elapsed())
                    : Fail<TResponse>(KeyControllerOutcome.InvalidResponse, message, status, Elapsed());
            }
        }
    }

    /// <summary>Et svar er kun komplet, når alle nøgler har et id, og intet id står to gange.</summary>
    private static string? FindSnapshotError(List<KeyDto> keys)
    {
        if (keys.Any(x => x is null))
        {
            return "Svaret fra GetAll indeholder en tom nøgle.";
        }
        if (keys.Any(x => x.Id == Guid.Empty))
        {
            return "Svaret fra GetAll indeholder en nøgle uden id.";
        }

        var duplicate = keys.GroupBy(x => x.Id).FirstOrDefault(x => x.Count() > 1);
        return duplicate is null ? null : $"Svaret fra GetAll indeholder nøglen {duplicate.Key} flere gange.";
    }

    private static (KeyControllerOutcome Outcome, string Message) Classify(HttpResponseMessage response, string operation, string payload)
    {
        var status = (int)response.StatusCode;
        var outcome = response.StatusCode switch
        {
            HttpStatusCode.BadRequest => KeyControllerOutcome.BadRequest,
            HttpStatusCode.Unauthorized => KeyControllerOutcome.Unauthorized,
            HttpStatusCode.Forbidden => KeyControllerOutcome.Forbidden,
            HttpStatusCode.NotFound => KeyControllerOutcome.NotFound,
            HttpStatusCode.Conflict => KeyControllerOutcome.Conflict,
            HttpStatusCode.TooManyRequests => KeyControllerOutcome.TooManyRequests,
            _ when status >= 500 => KeyControllerOutcome.ServerError,
            _ => KeyControllerOutcome.UnexpectedStatus
        };

        var hint = outcome switch
        {
            KeyControllerOutcome.Unauthorized => " Servicen afviste Master Key. Kontrollér, at KeyMasters Master Key er den samme som ApiKeys:MasterKey på servicen.",
            KeyControllerOutcome.Forbidden => " Nøglen har ikke adgang. KeyController kræver Master Key.",
            KeyControllerOutcome.TooManyRequests => response.Headers.RetryAfter?.Delta is { } delta
                ? $" Servicen begrænser kald. Prøv igen om {Math.Ceiling(delta.TotalSeconds):0} sekunder."
                : " Servicen begrænser kald. Prøv igen senere.",
            KeyControllerOutcome.ServerError => " Fejlen er på servicen. Prøv igen senere, eller kontakt servicens ansvarlige.",
            _ => string.Empty
        };

        var detail = ErrorDetail(payload);
        var message = $"Servicen svarede {status} {response.ReasonPhrase} på {operation}.{hint}" +
                      (string.IsNullOrWhiteSpace(detail) ? string.Empty : $" Svar: {detail}");
        return (outcome, message);
    }

    /// <summary>ProblemDetails' detail eller title, ellers den rå body afkortet. Redigeres altid.</summary>
    private static string? ErrorDetail(string payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
        {
            return null;
        }

        string? detail = null;
        try
        {
            var error = JsonSerializer.Deserialize<ErrorResponseDto>(payload, JsonOptions);
            detail = error?.Detail ?? error?.Title;
        }
        catch (JsonException)
        {
            // Ikke ProblemDetails. Brug den rå tekst.
        }

        return SecretRedactor.Redact(detail ?? payload).Truncate(MaxDetailLength);
    }

    /// <summary>Læser svaret, men højst MaxResponseBytes. Et større svar giver InvalidDataException.</summary>
    private static async Task<string> ReadBodyAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.Content.Headers.ContentLength > MaxResponseBytes)
        {
            throw new InvalidDataException();
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var buffer = new MemoryStream();
        var chunk = new byte[16 * 1024];
        int read;
        while ((read = await stream.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > MaxResponseBytes)
            {
                throw new InvalidDataException();
            }

            buffer.Write(chunk, 0, read);
        }

        return Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
    }

    private static KeyControllerResult<T> Fail<T>(KeyControllerOutcome outcome, string message, int? status, TimeSpan duration) =>
        KeyControllerResult<T>.From(KeyControllerResult.Failed(outcome, SecretRedactor.Redact(message), status, duration));

    private static string UnknownText(string operation, string message) =>
        $"{message} Det er ukendt, om {operation} blev udført på servicen. Kontrollér nøglelisten, før du prøver igen. KeyMaster gentager ikke kaldet.";

    /// <summary>KeyController-URL'en med operationen tilføjet til stien, fx .../api/Keys + GetAll. Query og fragment bevares ikke.</summary>
    public static Uri OperationUri(Uri baseUrl, string operation)
    {
        var builder = new UriBuilder(baseUrl) { Query = string.Empty, Fragment = string.Empty };
        builder.Path = builder.Path.TrimEnd('/') + "/" + operation;
        return builder.Uri;
    }

    /// <summary>Fejl, hvor anmodningen med sikkerhed ikke nåede servicen (navn, forbindelse eller TLS).</summary>
    private static bool NotSent(HttpRequestException exception) => exception.HttpRequestError is
        HttpRequestError.NameResolutionError or HttpRequestError.ConnectionError or
        HttpRequestError.SecureConnectionError or HttpRequestError.ProxyTunnelError;

    private static OutboundBlockedException? FindBlocked(Exception exception)
    {
        for (var current = exception.InnerException; current is not null; current = current.InnerException)
        {
            if (current is OutboundBlockedException blocked)
            {
                return blocked;
            }
        }

        return null;
    }

    private static string Authority(Uri uri) => uri.GetLeftPart(UriPartial.Authority);

    private static string Describe(Type type) =>
        type.IsGenericType ? $"en liste af {type.GetGenericArguments()[0].Name}" : type.Name;

    private static Exception Innermost(Exception exception)
    {
        while (exception.InnerException is not null)
        {
            exception = exception.InnerException;
        }

        return exception;
    }
}
