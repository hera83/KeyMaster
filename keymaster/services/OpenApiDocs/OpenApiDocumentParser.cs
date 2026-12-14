using System.Text.Json;
using keymaster.Services.OpenApiDocs.Dtos.Documents;

namespace keymaster.Services.OpenApiDocs;

/// <summary>
/// Læser et OpenAPI-dokument (3.x) eller Swagger-dokument (2.0) i JSON som tekst: titel, versioner og operationerne med
/// metode, sti, beskrivelse og linjen "Adgang: …". Der fortolkes intet som HTML eller markdown, og intet følges ($ref,
/// eksterne adresser). YAML understøttes ikke.
/// </summary>
public static class OpenApiDocumentParser
{
    /// <summary>Højst så mange operationer læses ud. OperationCount tæller alle.</summary>
    public const int MaxOperations = 1000;

    /// <summary>Tekster afkortes til så mange tegn.</summary>
    public const int MaxTextLength = 4000;

    private const string AccessPrefix = "Adgang:";

    private static readonly string[] Methods = ["get", "put", "post", "delete", "options", "head", "patch", "trace"];

    private static readonly JsonDocumentOptions Options = new()
    {
        MaxDepth = 256,
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    /// <summary>Læser dokumentet. Returnerer null og en dansk fejl, når teksten ikke er et OpenAPI- eller Swagger-dokument i JSON.</summary>
    public static OpenApiDocumentDto? Parse(string content, out string error)
    {
        error = string.Empty;
        JsonDocument json;
        try
        {
            json = JsonDocument.Parse(content, Options);
        }
        catch (JsonException)
        {
            error = "Svaret er ikke gyldig JSON. KeyMaster kan kun læse OpenAPI-dokumenter i JSON.";
            return null;
        }

        using (json)
        {
            var root = json.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                error = "Svaret er ikke et JSON-objekt.";
                return null;
            }

            var specVersion = Text(root, "openapi") ?? Text(root, "swagger");
            if (string.IsNullOrWhiteSpace(specVersion))
            {
                error = "Dokumentet har hverken feltet openapi eller swagger og er derfor ikke et OpenAPI-dokument.";
                return null;
            }

            if (!root.TryGetProperty("paths", out var paths) || paths.ValueKind != JsonValueKind.Object)
            {
                error = "Dokumentet har ingen paths.";
                return null;
            }

            var document = new OpenApiDocumentDto { SpecVersion = Limit(specVersion)! };
            if (root.TryGetProperty("info", out var info) && info.ValueKind == JsonValueKind.Object)
            {
                document.Title = Limit(Text(info, "title"));
                document.Version = Limit(Text(info, "version"));
                document.Description = Limit(Text(info, "description"));
            }

            foreach (var path in paths.EnumerateObject())
            {
                if (path.Value.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                foreach (var operation in path.Value.EnumerateObject())
                {
                    var method = operation.Name.ToLowerInvariant();
                    if (!Methods.Contains(method) || operation.Value.ValueKind != JsonValueKind.Object)
                    {
                        continue;
                    }

                    document.OperationCount++;
                    if (document.Operations.Count < MaxOperations)
                    {
                        document.Operations.Add(ReadOperation(method, path.Name, operation.Value));
                    }
                }
            }

            return document;
        }
    }

    /// <summary>Deler en beskrivelse i selve beskrivelsen og teksten efter "Adgang:" (linjen fra templatens AccessDescriptionTransformer).</summary>
    public static (string? Description, string? Access) SplitAccess(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return (null, null);
        }

        string? access = null;
        var lines = new List<string>();
        foreach (var line in description.Replace("\r\n", "\n").Split('\n'))
        {
            var trimmed = line.Trim();
            if (access is null && trimmed.StartsWith(AccessPrefix, StringComparison.OrdinalIgnoreCase))
            {
                access = trimmed[AccessPrefix.Length..].Trim();
                continue;
            }

            lines.Add(line);
        }

        var rest = string.Join("\n", lines).Trim();
        return (rest.Length == 0 ? null : rest, string.IsNullOrEmpty(access) ? null : access);
    }

    private static OpenApiOperationDto ReadOperation(string method, string path, JsonElement operation)
    {
        var (description, access) = SplitAccess(Text(operation, "description"));
        var tags = operation.TryGetProperty("tags", out var tagArray) && tagArray.ValueKind == JsonValueKind.Array
            ? tagArray.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => Limit(x.GetString())!).Take(20).ToList()
            : [];

        return new OpenApiOperationDto
        {
            Method = method.ToUpperInvariant(),
            Path = Limit(path)!,
            OperationId = Limit(Text(operation, "operationId")),
            Summary = Limit(Text(operation, "summary")),
            Description = Limit(description),
            Access = Limit(access),
            Tags = tags,
            Deprecated = operation.TryGetProperty("deprecated", out var deprecated) && deprecated.ValueKind == JsonValueKind.True
        };
    }

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static string? Limit(string? text) =>
        text is null || text.Length <= MaxTextLength ? text : text[..MaxTextLength] + "…";
}
