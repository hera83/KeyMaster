using System.Diagnostics;
using System.Text.Json;
using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Outbound;
using keymaster.Services.McpMonitor.Dtos.Catalog;
using keymaster.Services.McpMonitor.Dtos.Results;
using keymaster.Services.McpMonitor.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace keymaster.Services.McpMonitor;

/// <summary>
/// MCP-kontrollerne med den officielle C# SDK som klient. Hvert kald opretter sin egen forbindelse (serverne er stateless),
/// sender nøglen i x-api-key og lukker forbindelsen igen. SDK'et får ingen logger, så argumenter og svar aldrig logges.
/// </summary>
public class McpMonitorService(IHttpMessageHandlerFactory handlerFactory) : IMcpMonitorService
{
    public const string ApiKeyHeader = "x-api-key";

    /// <summary>Højst så mange sider pr. liste i kataloget.</summary>
    public const int MaxPages = 50;

    /// <summary>Højst så mange poster pr. slags i kataloget.</summary>
    public const int MaxItemsPerKind = 1000;

    /// <summary>Kataloget må højst fylde så meget som JSON (samme grænse som kolonnen CatalogJson).</summary>
    public const int MaxCatalogLength = 1024 * 1024;

    private static readonly JsonSerializerOptions CatalogJsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    private static readonly string ClientVersion = typeof(McpMonitorService).Assembly.GetName().Version?.ToString(3) ?? "1.0.0";

    public Task<McpProbeResultDto> ProbeAsync(McpConnection connection, CancellationToken cancellationToken = default) =>
        RunAsync(connection, (client, _) =>
        {
            // Protokolforhandlingen (server/discover eller initialize) er selve kontrollen. ping findes ikke i alle
            // protokolversioner (2026-07-28 svarer 404), så den bruges ikke.
            var capabilities = client.ServerCapabilities;
            return Task.FromResult(new McpProbeResultDto
            {
                Outcome = McpCallOutcome.Success,
                HasTools = capabilities?.Tools is not null,
                HasPrompts = capabilities?.Prompts is not null,
                HasResources = capabilities?.Resources is not null
            });
        }, (outcome, message, info) => new McpProbeResultDto
        {
            Outcome = outcome, Message = message, StatusCode = info.StatusCode, JsonRpcCode = info.JsonRpcCode
        }, cancellationToken);

    public Task<McpDiscoveryResultDto> DiscoverAsync(McpConnection connection, CancellationToken cancellationToken = default) =>
        RunAsync(connection, async (client, ct) =>
        {
            var capabilities = client.ServerCapabilities;
            List<McpCatalogItemDto> items = [];

            if (capabilities?.Tools is not null)
            {
                var tools = await PagesAsync(cursor => client.ListToolsAsync(new ListToolsRequestParams { Cursor = cursor }, ct),
                    page => (page.Tools, page.NextCursor));
                if (tools is null)
                {
                    return TooLarge("tools");
                }

                items.AddRange(tools.Select(ToItem));
            }

            if (capabilities?.Prompts is not null)
            {
                var prompts = await PagesAsync(cursor => client.ListPromptsAsync(new ListPromptsRequestParams { Cursor = cursor }, ct),
                    page => (page.Prompts, page.NextCursor));
                if (prompts is null)
                {
                    return TooLarge("prompts");
                }

                items.AddRange(prompts.Select(ToItem));
            }

            if (capabilities?.Resources is not null)
            {
                var resources = await PagesAsync(cursor => client.ListResourcesAsync(new ListResourcesRequestParams { Cursor = cursor }, ct),
                    page => (page.Resources, page.NextCursor));
                var templates = await PagesAsync(cursor => client.ListResourceTemplatesAsync(new ListResourceTemplatesRequestParams { Cursor = cursor }, ct),
                    page => (page.ResourceTemplates, page.NextCursor));
                if (resources is null || templates is null)
                {
                    return TooLarge("resources");
                }

                items.AddRange(resources.Select(ToItem));
                items.AddRange(templates.Select(ToItem));
            }

            var catalog = new McpCatalogDto
            {
                ProtocolVersion = client.NegotiatedProtocolVersion,
                ServerName = Limit(client.ServerInfo?.Name, 200),
                ServerVersion = Limit(client.ServerInfo?.Version, 100),
                Items = items
                    .GroupBy(x => (x.Kind, x.Name)).Select(x => x.First())
                    .OrderBy(x => x.Kind).ThenBy(x => x.Name, StringComparer.Ordinal).ToList()
            };

            if (SerializeItems(catalog.Items).Length > MaxCatalogLength)
            {
                return TooLarge("kataloget");
            }

            return new McpDiscoveryResultDto { Outcome = McpCallOutcome.Success, Catalog = catalog };
        }, (outcome, message, info) => new McpDiscoveryResultDto
        {
            Outcome = outcome, Message = message, StatusCode = info.StatusCode, JsonRpcCode = info.JsonRpcCode
        }, cancellationToken);

    public Task<McpToolCallResultDto> CallToolAsync(McpConnection connection, McpToolCall call, CancellationToken cancellationToken = default)
    {
        Dictionary<string, object?> arguments;
        try
        {
            using var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(call.ArgumentsJson) ? "{}" : call.ArgumentsJson);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return Task.FromResult(InvalidArguments("Argumenterne skal være et JSON-objekt."));
            }

            arguments = document.RootElement.EnumerateObject().ToDictionary(x => x.Name, x => (object?)x.Value.Clone());
        }
        catch (JsonException)
        {
            return Task.FromResult(InvalidArguments("Argumenterne er ikke gyldig JSON."));
        }

        return RunAsync(connection, async (client, ct) =>
        {
            var result = await client.CallToolAsync(call.Name, arguments, cancellationToken: ct);
            bool? found = null;
            if (!string.IsNullOrEmpty(call.ExpectedText))
            {
                var text = string.Concat(result.Content.OfType<TextContentBlock>().Select(x => x.Text)) + result.StructuredContent?.ToString();
                found = text.Contains(call.ExpectedText, StringComparison.Ordinal);
            }

            return new McpToolCallResultDto { Outcome = McpCallOutcome.Success, IsError = result.IsError == true, ExpectedTextFound = found };
        }, (outcome, message, info) => new McpToolCallResultDto
        {
            Outcome = outcome, Message = message, StatusCode = info.StatusCode, JsonRpcCode = info.JsonRpcCode
        }, cancellationToken);
    }

    /// <summary>Katalogets poster som den JSON, der gemmes og hashes.</summary>
    public static string SerializeItems(IEnumerable<McpCatalogItemDto> items) => JsonSerializer.Serialize(items, CatalogJsonOptions);

    public static List<McpCatalogItemDto> DeserializeItems(string json) =>
        JsonSerializer.Deserialize<List<McpCatalogItemDto>>(json, CatalogJsonOptions) ?? [];

    private readonly record struct FailureInfo(int? StatusCode = null, int? JsonRpcCode = null);

    /// <summary>
    /// Opretter forbindelsen, kører handlingen og klassificerer fejl. Timeout gælder hele kaldet inkl. protokolforhandling.
    /// Resultatet får varighed, protokolversion og serverens navn og version.
    /// </summary>
    private async Task<T> RunAsync<T>(
        McpConnection connection,
        Func<McpClient, CancellationToken, Task<T>> action,
        Func<McpCallOutcome, string, FailureInfo, T> fail,
        CancellationToken cancellationToken) where T : McpResultDto
    {
        var origin = OutboundUrl.Origin(connection.Endpoint);
        using var streaming = OutboundStreamingClient.Create(handlerFactory, OutboundClients.Monitor, connection.Timeout);
        var timeout = streaming.Client.Timeout;
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(timeout);

        var started = Stopwatch.GetTimestamp();
        string? protocol = null, serverName = null, serverVersion = null;

        T Failed(McpCallOutcome outcome, string message, FailureInfo info = default)
        {
            var result = fail(outcome, SecretRedactor.Redact(message), info);
            return Stamp(result);
        }

        T Stamp(T result)
        {
            Set(result, Stopwatch.GetElapsedTime(started), protocol, serverName, serverVersion);
            return result;
        }

        try
        {
            var headers = new Dictionary<string, string>();
            if (connection.HasApiKey)
            {
                headers[ApiKeyHeader] = connection.ApiKey!;
            }

            await using var transport = new HttpClientTransport(new HttpClientTransportOptions
            {
                Endpoint = connection.Endpoint,
                TransportMode = HttpTransportMode.StreamableHttp,
                EnableStandaloneGetStream = false,
                ConnectionTimeout = timeout,
                AdditionalHeaders = headers,
                Name = "KeyMaster"
            }, streaming.Client, NullLoggerFactory.Instance, ownsHttpClient: false);

            await using var client = await McpClient.CreateAsync(transport, new McpClientOptions
            {
                ClientInfo = new Implementation { Name = "KeyMaster", Version = ClientVersion },
                InitializationTimeout = timeout,
                DiscoverProbeTimeout = timeout
            }, NullLoggerFactory.Instance, timeoutSource.Token);

            protocol = Limit(client.NegotiatedProtocolVersion, 20);
            serverName = Limit(SecretRedactor.Redact(client.ServerInfo?.Name), 200);
            serverVersion = Limit(SecretRedactor.Redact(client.ServerInfo?.Version), 100);

            var result = await action(client, timeoutSource.Token);
            if (streaming.LimitExceeded)
            {
                return Failed(McpCallOutcome.TooLarge, $"Svaret fra {origin} er større end grænsen på {streaming.MaxResponseBytes / 1024} KB.");
            }

            return Stamp(result);
        }
        catch (Exception) when (streaming.LimitExceeded)
        {
            return Failed(McpCallOutcome.TooLarge, $"Svaret fra {origin} er større end grænsen på {streaming.MaxResponseBytes / 1024} KB.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            if (Find<OutboundRedirectException>(ex) is { } redirect)
            {
                return Failed(McpCallOutcome.Redirect, redirect.Reason, new FailureInfo(redirect.StatusCode));
            }

            if (Find<OutboundBlockedException>(ex) is { } blocked)
            {
                return Failed(McpCallOutcome.Blocked, $"KeyMaster blokerede kaldet: {blocked.Reason}");
            }

            if ((timeoutSource.IsCancellationRequested && Find<OperationCanceledException>(ex) is not null) || Find<TimeoutException>(ex) is not null)
            {
                return Failed(McpCallOutcome.Timeout, $"{origin} svarede ikke inden for {timeout.TotalSeconds:0} sekunder.");
            }

            if (Find<HttpRequestException>(ex) is { StatusCode: { } status })
            {
                return Failed(McpCallOutcome.HttpStatus, $"MCP-serveren svarede HTTP {(int)status}.", new FailureInfo((int)status));
            }

            if (Find<UnsupportedProtocolVersionException>(ex) is not null
                || Find<McpProtocolException>(ex) is { ErrorCode: McpErrorCode.UnsupportedProtocolVersion })
            {
                return Failed(McpCallOutcome.UnsupportedProtocol,
                    "MCP-serveren understøtter ingen af de protokolversioner, KeyMaster kan bruge.");
            }

            if (Find<McpProtocolException>(ex) is { } protocolError)
            {
                return Failed(McpCallOutcome.JsonRpcError,
                    $"MCP-serveren svarede med JSON-RPC-fejl {(int)protocolError.ErrorCode}: {Limit(protocolError.Message, 300)}",
                    new FailureInfo(JsonRpcCode: (int)protocolError.ErrorCode));
            }

            if (Find<HttpRequestException>(ex) is { } request)
            {
                var detail = Limit(Innermost(request).Message, 300);
                return request.HttpRequestError switch
                {
                    HttpRequestError.NameResolutionError => Failed(McpCallOutcome.DnsFailure, request.Message),
                    HttpRequestError.SecureConnectionError => Failed(McpCallOutcome.TlsFailure, $"TLS-forhandlingen med {origin} mislykkedes: {detail}"),
                    HttpRequestError.InvalidResponse or HttpRequestError.ResponseEnded =>
                        Failed(McpCallOutcome.InvalidResponse, $"Svaret fra {origin} kunne ikke læses: {detail}"),
                    _ => Failed(McpCallOutcome.ConnectionFailed, $"Kunne ikke forbinde til {origin}: {detail}")
                };
            }

            if (Find<JsonException>(ex) is not null || ex is McpException or ClientTransportClosedException or IOException or InvalidOperationException)
            {
                return Failed(McpCallOutcome.InvalidResponse, $"Svaret fra {origin} er ikke gyldig MCP: {Limit(Innermost(ex).Message, 300)}");
            }

            throw;
        }
    }

    private static void Set(McpResultDto result, TimeSpan duration, string? protocol, string? serverName, string? serverVersion)
    {
        result.Duration = duration;
        result.ProtocolVersion = protocol;
        result.ServerName = serverName;
        result.ServerVersion = serverVersion;
    }

    /// <summary>Henter alle sider af en liste. Null, når der er for mange sider eller poster, eller serveren gentager en side.</summary>
    private static async Task<List<TItem>?> PagesAsync<TPage, TItem>(
        Func<string?, ValueTask<TPage>> fetch, Func<TPage, (IList<TItem> Items, string? NextCursor)> select)
    {
        List<TItem> items = [];
        HashSet<string> cursors = [];
        string? cursor = null;
        for (var page = 0; page < MaxPages; page++)
        {
            var (pageItems, next) = select(await fetch(cursor));
            items.AddRange(pageItems);
            if (items.Count > MaxItemsPerKind)
            {
                return null;
            }

            if (string.IsNullOrEmpty(next))
            {
                return items;
            }

            if (!cursors.Add(next))
            {
                return null;
            }

            cursor = next;
        }

        return null;
    }

    private static McpDiscoveryResultDto TooLarge(string what) => new()
    {
        Outcome = McpCallOutcome.TooLarge,
        Message = $"Kataloget kunne ikke hentes helt ({what}): mere end {MaxItemsPerKind} poster, mere end {MaxPages} sider, " +
                  $"mere end {MaxCatalogLength / 1024} KB i alt, eller serveren sendte den samme side igen."
    };

    private static McpToolCallResultDto InvalidArguments(string message) => new()
    {
        Outcome = McpCallOutcome.InvalidResponse,
        Message = $"Tool-testen kunne ikke køres: {message}"
    };

    private static McpCatalogItemDto ToItem(Tool tool)
    {
        var annotations = tool.Annotations;
        return new McpCatalogItemDto
        {
            Kind = McpCatalogItemKind.Tool,
            Name = tool.Name,
            Title = tool.Title,
            Description = tool.Description,
            InputSchema = CanonicalJson.Canonicalize(tool.InputSchema),
            OutputSchema = tool.OutputSchema is { } output ? CanonicalJson.Canonicalize(output) : null,
            Annotations = annotations is null ? null : Canonical(annotations),
            ReadOnlyHint = annotations?.ReadOnlyHint,
            DestructiveHint = annotations?.DestructiveHint,
            IdempotentHint = annotations?.IdempotentHint,
            OpenWorldHint = annotations?.OpenWorldHint
        };
    }

    private static McpCatalogItemDto ToItem(Prompt prompt) => new()
    {
        Kind = McpCatalogItemKind.Prompt,
        Name = prompt.Name,
        Title = prompt.Title,
        Description = prompt.Description,
        Arguments = prompt.Arguments is { Count: > 0 } arguments ? Canonical(arguments) : null
    };

    private static McpCatalogItemDto ToItem(Resource resource) => new()
    {
        Kind = McpCatalogItemKind.Resource,
        Name = resource.Uri,
        Label = resource.Name,
        Title = resource.Title,
        Description = resource.Description,
        MimeType = resource.MimeType
    };

    private static McpCatalogItemDto ToItem(ResourceTemplate template) => new()
    {
        Kind = McpCatalogItemKind.ResourceTemplate,
        Name = template.UriTemplate,
        Label = template.Name,
        Title = template.Title,
        Description = template.Description,
        MimeType = template.MimeType
    };

    private static string Canonical<TValue>(TValue value) =>
        CanonicalJson.Canonicalize(JsonSerializer.SerializeToElement(value, McpJsonUtilities.DefaultOptions));

    private static string? Limit(string? text, int length) =>
        text is null ? null : text.Length <= length ? text : text[..length] + "…";

    private static TException? Find<TException>(Exception exception) where TException : Exception
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is TException match)
            {
                return match;
            }

            if (current is AggregateException aggregate && aggregate.InnerExceptions.Count > 0)
            {
                foreach (var inner in aggregate.InnerExceptions)
                {
                    if (Find<TException>(inner) is { } found)
                    {
                        return found;
                    }
                }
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
