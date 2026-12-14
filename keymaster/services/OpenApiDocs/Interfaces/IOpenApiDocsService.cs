using keymaster.Services.OpenApiDocs.Dtos.Documents;

namespace keymaster.Services.OpenApiDocs.Interfaces;

/// <summary>Henter en services OpenAPI-dokument via Docs-klienten (tilladte destinationer, ingen omdirigeringer, grænse for tid og størrelse).</summary>
public interface IOpenApiDocsService
{
    /// <summary>Henter og læser dokumentet. Fejl kastes ikke, men står i resultatets Outcome og Message.</summary>
    Task<FetchOpenApiResultDto> FetchAsync(FetchOpenApiRequestDto request, CancellationToken cancellationToken = default);
}
