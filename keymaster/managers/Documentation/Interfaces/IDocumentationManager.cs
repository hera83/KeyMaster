using keymaster.Managers.Documentation.Dtos;
using keymaster.Repositories.Services.Dtos;

namespace keymaster.Managers.Documentation.Interfaces;

/// <summary>Siden Dokumentation: OpenAPI, MCP-katalog og KeyController-kontrakt pr. service og hentning af OpenAPI-dokumenter.</summary>
public interface IDocumentationManager
{
    /// <summary>De services, brugeren har adgang til (uden arkiverede), med OpenAPI, MCP-katalog og KeyController.</summary>
    Task<List<DocumentationServiceDto>> GetOverviewAsync(ServiceAccessDto access, CancellationToken cancellationToken = default);

    /// <summary>Servicen uden dokumenter (til kontrol af adgang), eller null.</summary>
    Task<ServiceDto?> GetServiceAsync(Guid serviceId, CancellationToken cancellationToken = default);

    /// <summary>Servicens gemte OpenAPI-dokument læst som tekst, eller null, hvis servicen ikke findes.</summary>
    Task<OpenApiDocumentationDto?> GetOpenApiAsync(Guid serviceId, CancellationToken cancellationToken = default);

    /// <summary>Henter OpenAPI-dokumentet fra servicen og gemmer det. Skriver i revisionsloggen.</summary>
    Task<RefreshOpenApiResultDto> RefreshOpenApiAsync(Guid serviceId, CancellationToken cancellationToken = default);
}
