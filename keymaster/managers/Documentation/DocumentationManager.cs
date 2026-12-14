using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Audit;
using keymaster.Managers.Documentation.Dtos;
using keymaster.Managers.Documentation.Interfaces;
using keymaster.Repositories.ApiDocuments.Dtos;
using keymaster.Repositories.ApiDocuments.Interfaces;
using keymaster.Repositories.McpCatalogSnapshots.Interfaces;
using keymaster.Repositories.Services.Dtos;
using keymaster.Repositories.Services.Interfaces;
using keymaster.Services.OpenApiDocs;
using keymaster.Services.OpenApiDocs.Dtos.Documents;
using keymaster.Services.OpenApiDocs.Interfaces;

namespace keymaster.Managers.Documentation;

public class DocumentationManager(
    IServiceRepository serviceRepository,
    IApiDocumentRepository apiDocumentRepository,
    IMcpCatalogSnapshotRepository catalogRepository,
    IOpenApiDocsService openApiDocsService,
    IAuditTrail auditTrail,
    TimeProvider timeProvider) : IDocumentationManager
{
    public async Task<List<DocumentationServiceDto>> GetOverviewAsync(ServiceAccessDto access, CancellationToken cancellationToken = default)
    {
        var ids = await serviceRepository.GetVisibleIdsAsync(access, cancellationToken);
        var services = await serviceRepository.GetManyAsync(ids, cancellationToken);
        var documents = (await apiDocumentRepository.GetSummariesAsync(ids, cancellationToken)).ToDictionary(x => x.ServiceId);
        var catalogs = (await catalogRepository.GetLatestSummariesAsync(ids, cancellationToken)).ToDictionary(x => x.ServiceId);

        return services
            .Select(x => new DocumentationServiceDto
            {
                Service = x,
                OpenApi = documents.GetValueOrDefault(x.Id),
                McpCatalog = catalogs.GetValueOrDefault(x.Id)
            })
            .ToList();
    }

    public Task<ServiceDto?> GetServiceAsync(Guid serviceId, CancellationToken cancellationToken = default) =>
        serviceRepository.GetByIdAsync(serviceId, cancellationToken);

    public async Task<OpenApiDocumentationDto?> GetOpenApiAsync(Guid serviceId, CancellationToken cancellationToken = default)
    {
        var service = await serviceRepository.GetByIdAsync(serviceId, cancellationToken);
        if (service is null)
        {
            return null;
        }

        var document = await apiDocumentRepository.GetByServiceIdAsync(serviceId, cancellationToken);
        var result = new OpenApiDocumentationDto { Service = service, Document = document };
        if (document?.Content is { } content)
        {
            result.Parsed = OpenApiDocumentParser.Parse(content, out var error);
            result.ParseError = result.Parsed is null ? error : null;
        }

        return result;
    }

    public async Task<RefreshOpenApiResultDto> RefreshOpenApiAsync(Guid serviceId, CancellationToken cancellationToken = default)
    {
        var service = await serviceRepository.GetByIdAsync(serviceId, cancellationToken);
        if (service is null)
        {
            return new RefreshOpenApiResultDto { Result = RefreshOpenApiResult.NotFound };
        }

        if (service.Status == ServiceStatus.Archived)
        {
            return new RefreshOpenApiResultDto { Result = RefreshOpenApiResult.Archived };
        }

        if (string.IsNullOrWhiteSpace(service.OpenApiUrl) || !Uri.TryCreate(service.OpenApiUrl, UriKind.Absolute, out var url))
        {
            return new RefreshOpenApiResultDto { Result = RefreshOpenApiResult.NoUrl };
        }

        var fetched = await openApiDocsService.FetchAsync(new FetchOpenApiRequestDto { Url = url }, cancellationToken);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (!fetched.Succeeded || fetched.Document is null || fetched.Content is null || fetched.Sha256 is null)
        {
            var message = string.IsNullOrWhiteSpace(fetched.Message) ? fetched.Outcome.GetDisplayName() : fetched.Message;
            await apiDocumentRepository.SaveFailedAsync(serviceId, service.OpenApiUrl, message, now, cancellationToken);
            await auditTrail.RecordAsync(Record(service, AuditResult.Failure, $"Hentning mislykkedes: {message}"), cancellationToken);
            return new RefreshOpenApiResultDto { Result = RefreshOpenApiResult.Failed, Message = message };
        }

        var changed = await apiDocumentRepository.SaveFetchedAsync(serviceId, new SaveFetchedApiDocumentDto
        {
            SourceUrl = service.OpenApiUrl,
            Content = fetched.Content,
            ContentHash = fetched.Sha256,
            SizeBytes = fetched.SizeBytes,
            SpecVersion = fetched.Document.SpecVersion,
            Title = fetched.Document.Title,
            DocumentVersion = fetched.Document.Version,
            OperationCount = fetched.Document.OperationCount,
            FetchedAt = now
        }, cancellationToken);

        var summary = $"{fetched.Document.OperationCount} operationer, {(changed ? "nyt eller ændret" : "uændret")} (SHA-256 {fetched.Sha256[..12]}…)";
        await auditTrail.RecordAsync(Record(service, AuditResult.Success, $"Dokumentet: {summary}"), cancellationToken);
        return new RefreshOpenApiResultDto
        {
            Result = changed ? RefreshOpenApiResult.Fetched : RefreshOpenApiResult.Unchanged,
            OperationCount = fetched.Document.OperationCount
        };
    }

    private static AuditRecord Record(ServiceDto service, AuditResult result, string changes) => new()
    {
        Action = AuditActions.ServiceOpenApiFetched,
        Result = result,
        TargetType = AuditTargets.Service,
        TargetId = service.Id.ToString(),
        TargetName = $"{service.Name} ({service.Environment.GetDisplayName()})",
        ServiceId = service.Id,
        ServiceName = service.Name,
        Environment = service.Environment.GetDisplayName(),
        Changes = changes
    };
}
