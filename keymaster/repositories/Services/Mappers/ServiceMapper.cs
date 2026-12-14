using System.Linq.Expressions;
using keymaster.Data.Models;
using keymaster.Repositories.Services.Dtos;

namespace keymaster.Repositories.Services.Mappers;

public static class ServiceMapper
{
    public static readonly Expression<Func<Service, ServiceDto>> ToDtoExpression = x => new ServiceDto
    {
        Id = x.Id,
        Name = x.Name,
        Environment = x.Environment,
        Group = x.Group,
        Description = x.Description,
        OwnerName = x.OwnerName,
        OwnerEmail = x.OwnerEmail,
        Version = x.Version,
        ProjectType = x.ProjectType,
        BaseUrl = x.BaseUrl,
        OpenApiUrl = x.OpenApiUrl,
        Status = x.Status,
        ActivatedAt = x.ActivatedAt,
        ArchivedAt = x.ArchivedAt,
        ArchivedReason = x.ArchivedReason,
        ConcurrencyStamp = x.ConcurrencyStamp,
        ContractVersion = x.ContractVersion,
        KeysSyncedAt = x.KeysSyncedAt,
        KeysSyncAttemptedAt = x.KeysSyncAttemptedAt,
        KeysStale = x.KeysStale,
        KeysSyncFailures = x.KeysSyncFailures,
        KeysSyncSuccesses = x.KeysSyncSuccesses,
        KeyControllerTest = x.KeyControllerTestedAt == null ? null : new KeyControllerTestDto
        {
            TestedAt = x.KeyControllerTestedAt.Value,
            Outcome = x.KeyControllerTestOutcome ?? string.Empty,
            Message = x.KeyControllerTestMessage,
            StatusCode = x.KeyControllerTestStatusCode,
            DurationMs = x.KeyControllerTestDurationMs,
            KeyCount = x.KeyControllerTestKeyCount
        },
        CreatedAt = x.CreatedAt,
        UpdatedAt = x.UpdatedAt,
        Endpoints = x.Endpoints.OrderBy(e => e.Kind).Select(e => new ServiceEndpointDto
        {
            Kind = e.Kind,
            Url = e.Url,
            Enabled = e.Enabled,
            TimeoutSeconds = e.TimeoutSeconds,
            ExpectedStatus = e.ExpectedStatus
        }).ToList(),
        Credentials = x.Credentials.OrderBy(c => c.Purpose).Select(c => new ServiceCredentialDto
        {
            Purpose = c.Purpose,
            SecretId = c.SecretId,
            LastValidatedAt = c.LastValidatedAt,
            RotatedAt = c.RotatedAt,
            CreatedAt = c.CreatedAt
        }).ToList()
    };

    private static readonly Func<Service, ServiceDto> CompiledToDto = ToDtoExpression.Compile();

    public static readonly Expression<Func<Service, ServiceListItemDto>> ToListItemExpression = x => new ServiceListItemDto
    {
        Id = x.Id,
        Name = x.Name,
        Environment = x.Environment,
        Group = x.Group,
        Description = x.Description,
        OwnerName = x.OwnerName,
        Status = x.Status,
        KeyControllerUrl = x.Endpoints.Where(e => e.Kind == ServiceEndpointKind.KeyController).Select(e => e.Url).FirstOrDefault(),
        HasRest = x.Endpoints.Any(e => e.Kind == ServiceEndpointKind.Rest),
        HasMcp = x.Endpoints.Any(e => e.Kind == ServiceEndpointKind.Mcp),
        UpdatedAt = x.UpdatedAt
    };

    public static readonly Expression<Func<Service, ServiceSummaryDto>> ToSummaryExpression = x => new ServiceSummaryDto
    {
        Id = x.Id,
        Name = x.Name,
        Environment = x.Environment,
        Status = x.Status
    };

    /// <summary>Kun til en entity, hvor Endpoints og Credentials er indlæst.</summary>
    public static ServiceDto ToDto(this Service entity) => CompiledToDto(entity);

    public static Service ToEntity(this CreateServiceDto dto)
    {
        var entity = new Service { Status = ServiceStatus.Draft };
        dto.ApplyTo(entity);
        entity.Credentials.Add(new ServiceCredential { Purpose = ServiceCredentialPurpose.Master, SecretId = dto.MasterKeySecretId });
        if (dto.MonitorKeySecretId is { } monitorKeySecretId)
        {
            entity.Credentials.Add(new ServiceCredential { Purpose = ServiceCredentialPurpose.Monitor, SecretId = monitorKeySecretId });
        }

        return entity;
    }

    /// <summary>Kopierer felterne og retter grænsefladerne: en udfyldt URL giver en række, en tom fjerner den. Endpoints skal være indlæst.</summary>
    public static void ApplyTo(this SaveServiceDto dto, Service entity)
    {
        entity.Name = dto.Name.Trim();
        entity.Environment = dto.Environment;
        entity.Group = Clean(dto.Group);
        entity.Description = Clean(dto.Description);
        entity.OwnerName = Clean(dto.OwnerName);
        entity.OwnerEmail = Clean(dto.OwnerEmail);
        entity.Version = Clean(dto.Version);
        entity.ProjectType = dto.ProjectType;
        entity.BaseUrl = Clean(dto.BaseUrl);
        entity.OpenApiUrl = Clean(dto.OpenApiUrl);
        SetEndpoint(entity, ServiceEndpointKind.KeyController, dto.KeyControllerUrl);
        SetEndpoint(entity, ServiceEndpointKind.Rest, dto.RestUrl);
        SetEndpoint(entity, ServiceEndpointKind.Mcp, dto.McpUrl);
    }

    /// <summary>Adressen til kontrol af dubletter: uden mellemrum og afsluttende /, med små bogstaver.</summary>
    public static string UrlKey(string url) => url.Trim().TrimEnd('/').ToLowerInvariant();

    private static void SetEndpoint(Service entity, ServiceEndpointKind kind, string? url)
    {
        var existing = entity.Endpoints.FirstOrDefault(x => x.Kind == kind);
        var cleaned = Clean(url);
        if (cleaned is null)
        {
            if (existing is not null)
            {
                entity.Endpoints.Remove(existing);
            }

            return;
        }

        if (existing is null)
        {
            entity.Endpoints.Add(new ServiceEndpoint { Kind = kind, Url = cleaned, UrlKey = UrlKey(cleaned) });
            return;
        }

        existing.Url = cleaned;
        existing.UrlKey = UrlKey(cleaned);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
