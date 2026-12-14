using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Managers.Documentation.Dtos;
using keymaster.Services.KeyController;

namespace keymaster.ViewModels.Documentation;

public static class DocumentationViewModelMapper
{
    /// <summary>Så mange tegn af dokumentet vises på siden. Resten kan hentes med Download JSON.</summary>
    public const int JsonMaxLength = 500_000;

    private static readonly JsonSerializerOptions Indented = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static IndexDocumentationViewModel ToIndexDocumentationViewModel(this List<DocumentationServiceDto> services, bool hasAnyAccess) => new()
    {
        HasAnyAccess = hasAnyAccess,
        Services = services.Select(ToRow).ToList()
    };

    public static OpenApiDocumentationViewModel ToOpenApiDocumentationViewModel(
        this OpenApiDocumentationDto dto, bool canRefresh, bool canEditService)
    {
        var service = dto.Service;
        var document = dto.Document;
        var parsed = dto.Parsed;
        var isArchived = service.Status == ServiceStatus.Archived;
        var (json, truncated) = FormatJson(document?.Content);

        return new OpenApiDocumentationViewModel
        {
            ServiceId = service.Id,
            ServiceName = service.Name,
            EnvironmentText = service.Environment.GetDisplayName(),
            OpenApiUrl = service.OpenApiUrl,
            IsArchived = isArchived,
            CanRefresh = canRefresh && !isArchived && !string.IsNullOrWhiteSpace(service.OpenApiUrl),
            CanEditService = canEditService && !isArchived,
            HasDocument = document?.HasContent == true,
            LastAttemptAt = document?.LastAttemptAt,
            LastError = document?.LastError,
            FetchedAt = document?.FetchedAt,
            ChangedAt = document?.ChangedAt,
            SourceUrl = document?.SourceUrl,
            SpecVersion = parsed?.SpecVersion ?? document?.SpecVersion,
            Title = parsed?.Title ?? document?.Title,
            DocumentVersion = parsed?.Version ?? document?.DocumentVersion,
            Description = parsed?.Description,
            OperationCount = parsed?.OperationCount ?? document?.OperationCount ?? 0,
            SizeText = document?.HasContent == true ? Size(document.SizeBytes) : null,
            Hash = document?.ContentHash,
            ParseError = dto.ParseError,
            Operations = parsed?.Operations.Select(x => new OpenApiOperationViewModel
            {
                Method = x.Method,
                MethodTone = MethodTone(x.Method),
                Path = x.Path,
                Summary = x.Summary,
                Description = x.Description,
                Access = x.Access,
                OperationId = x.OperationId,
                TagsText = x.Tags.Count == 0 ? null : string.Join(", ", x.Tags),
                Deprecated = x.Deprecated
            }).ToList() ?? [],
            JsonText = json,
            JsonTruncated = truncated
        };
    }

    /// <summary>Filnavnet til Download JSON: servicens navn og miljø med kun bogstaver, tal og bindestreg.</summary>
    public static string ToJsonFileName(this OpenApiDocumentationDto dto)
    {
        var name = new string($"{dto.Service.Name}-{dto.Service.Environment}".ToLowerInvariant()
            .Select(c => char.IsAsciiLetterOrDigit(c) ? c : '-').ToArray());
        while (name.Contains("--", StringComparison.Ordinal))
        {
            name = name.Replace("--", "-", StringComparison.Ordinal);
        }

        return $"{name.Trim('-')}-openapi.json";
    }

    public static (bool Success, string Message) ToRefreshMessage(this RefreshOpenApiResultDto result) => result.Result switch
    {
        RefreshOpenApiResult.Fetched => (true, $"OpenAPI-dokumentet er hentet ({result.OperationCount} operationer)."),
        RefreshOpenApiResult.Unchanged => (true, $"OpenAPI-dokumentet er hentet og er uændret ({result.OperationCount} operationer)."),
        RefreshOpenApiResult.Archived => (false, "Servicen er arkiveret, så dokumentet kan ikke hentes."),
        RefreshOpenApiResult.NoUrl => (false, "Servicen har ingen OpenAPI-adresse. Tilføj den under Redigér service."),
        _ => (false, $"OpenAPI-dokumentet kunne ikke hentes: {result.Message} Det forrige dokument er beholdt.")
    };

    private static DocumentationServiceViewModel ToRow(DocumentationServiceDto dto)
    {
        var service = dto.Service;
        var openApi = dto.OpenApi;
        var catalog = dto.McpCatalog;
        var contract = KeyControllerContract.Find(service.ContractVersion);

        return new DocumentationServiceViewModel
        {
            Id = service.Id,
            Name = service.Name,
            EnvironmentText = service.Environment.GetDisplayName(),
            StatusText = service.Status == ServiceStatus.Active ? null : service.Status.GetDisplayName(),
            HasOpenApiUrl = !string.IsNullOrWhiteSpace(service.OpenApiUrl),
            HasOpenApiDocument = openApi?.HasContent == true,
            OpenApiText = openApi?.HasContent == true
                ? string.Join(" · ", new[] { openApi.SpecVersion is null ? null : $"OpenAPI {openApi.SpecVersion}", Count(openApi.OperationCount, "operation", "operationer") }.OfType<string>())
                : null,
            OpenApiFetchedAt = openApi?.FetchedAt,
            OpenApiFailed = openApi?.LastError is not null,
            HasMcp = service.UrlFor(ServiceEndpointKind.Mcp) is not null,
            McpText = catalog is null
                ? null
                : $"{Count(catalog.ToolCount, "tool", "tools")} · {Count(catalog.PromptCount, "prompt", "prompts")} · {Count(catalog.ResourceCount, "resource", "resources")}",
            McpSeenAt = catalog?.LastSeenAt,
            ContractText = contract?.DisplayName ?? $"Ukendt kontrakt ({service.ContractVersion})",
            KeysSyncedAt = service.KeysSyncedAt,
            KeysStale = service.KeysStale
        };
    }

    private static (string? Json, bool Truncated) FormatJson(string? content)
    {
        if (content is null)
        {
            return (null, false);
        }

        var text = content;
        try
        {
            var node = JsonNode.Parse(content, documentOptions: new JsonDocumentOptions { MaxDepth = 256, CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            if (node is not null)
            {
                text = node.ToJsonString(Indented);
            }
        }
        catch (JsonException)
        {
            // Vis teksten, som den er gemt.
        }

        return text.Length <= JsonMaxLength ? (text, false) : (text[..JsonMaxLength], true);
    }

    private static string MethodTone(string method) => method switch
    {
        "GET" => "blue",
        "POST" => "green",
        "PUT" or "PATCH" => "amber",
        "DELETE" => "red",
        _ => "gray"
    };

    private static string Count(int count, string singular, string plural) =>
        $"{count.ToString(CultureInfo.InvariantCulture)} {(count == 1 ? singular : plural)}";

    private static string Size(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} bytes",
        < 1024 * 1024 => string.Create(CultureInfo.GetCultureInfo("da-DK"), $"{bytes / 1024.0:0.#} KB"),
        _ => string.Create(CultureInfo.GetCultureInfo("da-DK"), $"{bytes / (1024.0 * 1024):0.#} MB")
    };
}
