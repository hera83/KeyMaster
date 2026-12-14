using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using keymaster.Data.Configurations;
using keymaster.Data.Models;
using keymaster.Repositories.ApiDocuments.Dtos;

namespace keymaster.Repositories.ApiDocuments.Mappers;

public static class ApiDocumentMapper
{
    public static readonly Expression<Func<ApiDocument, ApiDocumentSummaryDto>> ToSummaryDtoExpression = x => new ApiDocumentSummaryDto
    {
        ServiceId = x.ServiceId,
        SourceUrl = x.SourceUrl,
        HasContent = x.Content != null,
        ContentHash = x.ContentHash,
        SizeBytes = x.SizeBytes,
        SpecVersion = x.SpecVersion,
        Title = x.Title,
        DocumentVersion = x.DocumentVersion,
        OperationCount = x.OperationCount,
        FetchedAt = x.FetchedAt,
        ChangedAt = x.ChangedAt,
        LastAttemptAt = x.LastAttemptAt,
        LastError = x.LastError
    };

    public static readonly Expression<Func<ApiDocument, ApiDocumentDto>> ToDtoExpression = x => new ApiDocumentDto
    {
        ServiceId = x.ServiceId,
        SourceUrl = x.SourceUrl,
        HasContent = x.Content != null,
        ContentHash = x.ContentHash,
        SizeBytes = x.SizeBytes,
        SpecVersion = x.SpecVersion,
        Title = x.Title,
        DocumentVersion = x.DocumentVersion,
        OperationCount = x.OperationCount,
        FetchedAt = x.FetchedAt,
        ChangedAt = x.ChangedAt,
        LastAttemptAt = x.LastAttemptAt,
        LastError = x.LastError,
        Content = x.Content
    };

    /// <summary>Sætter et hentet dokument på rækken. Returnerer true, når indholdet er ændret.</summary>
    public static bool ApplyTo(this SaveFetchedApiDocumentDto dto, ApiDocument entity)
    {
        var changed = entity.Content is null || !string.Equals(entity.ContentHash, dto.ContentHash, StringComparison.Ordinal);
        entity.SourceUrl = Truncate(dto.SourceUrl, ApiDocumentConfiguration.SourceUrlLength);
        entity.FetchedAt = dto.FetchedAt;
        entity.LastAttemptAt = dto.FetchedAt;
        entity.LastError = null;
        if (changed)
        {
            entity.Content = dto.Content;
            entity.ContentHash = dto.ContentHash;
            entity.SizeBytes = dto.SizeBytes;
            entity.SpecVersion = Truncate(dto.SpecVersion, ApiDocumentConfiguration.SpecVersionLength);
            entity.Title = Truncate(dto.Title, ApiDocumentConfiguration.TitleLength);
            entity.DocumentVersion = Truncate(dto.DocumentVersion, ApiDocumentConfiguration.DocumentVersionLength);
            entity.OperationCount = dto.OperationCount;
            entity.ChangedAt = dto.FetchedAt;
        }

        return changed;
    }

    public static void ApplyFailure(ApiDocument entity, string sourceUrl, string error, DateTime attemptedAt)
    {
        entity.SourceUrl = Truncate(sourceUrl, ApiDocumentConfiguration.SourceUrlLength);
        entity.LastAttemptAt = attemptedAt;
        entity.LastError = Truncate(error, ApiDocumentConfiguration.LastErrorLength);
    }

    [return: NotNullIfNotNull(nameof(value))]
    private static string? Truncate(string? value, int length) =>
        value is null || value.Length <= length ? value : value[..length];
}
