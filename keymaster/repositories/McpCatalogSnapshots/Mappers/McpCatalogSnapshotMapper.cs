using System.Linq.Expressions;
using keymaster.Data.Configurations;
using keymaster.Data.Models;
using keymaster.Repositories.McpCatalogSnapshots.Dtos;

namespace keymaster.Repositories.McpCatalogSnapshots.Mappers;

public static class McpCatalogSnapshotMapper
{
    public static readonly Expression<Func<McpCatalogSnapshot, McpCatalogSnapshotDto>> ToDtoExpression = x => new McpCatalogSnapshotDto
    {
        Id = x.Id,
        ServiceId = x.ServiceId,
        DiscoveredAt = x.DiscoveredAt,
        LastSeenAt = x.LastSeenAt,
        SeenCount = x.SeenCount,
        Hash = x.Hash,
        ToolCount = x.ToolCount,
        PromptCount = x.PromptCount,
        ResourceCount = x.ResourceCount,
        ProtocolVersion = x.ProtocolVersion,
        ServerName = x.ServerName,
        ServerVersion = x.ServerVersion,
        CatalogJson = x.CatalogJson
    };

    public static readonly Expression<Func<McpCatalogSnapshot, McpCatalogSummaryDto>> ToSummaryDtoExpression = x => new McpCatalogSummaryDto
    {
        ServiceId = x.ServiceId,
        DiscoveredAt = x.DiscoveredAt,
        LastSeenAt = x.LastSeenAt,
        Hash = x.Hash,
        ToolCount = x.ToolCount,
        PromptCount = x.PromptCount,
        ResourceCount = x.ResourceCount,
        ProtocolVersion = x.ProtocolVersion,
        ServerName = x.ServerName,
        ServerVersion = x.ServerVersion
    };

    public static readonly Expression<Func<McpCatalogChange, McpCatalogChangeDto>> ToChangeDtoExpression = x => new McpCatalogChangeDto
    {
        Id = x.Id,
        ServiceId = x.ServiceId,
        SnapshotId = x.SnapshotId,
        PreviousSnapshotId = x.PreviousSnapshotId,
        DetectedAt = x.DetectedAt,
        ItemKind = x.ItemKind,
        ItemName = x.ItemName,
        ChangeKind = x.ChangeKind,
        Severity = x.Severity
    };

    private static readonly Func<McpCatalogSnapshot, McpCatalogSnapshotDto> CompiledToDto = ToDtoExpression.Compile();

    public static McpCatalogSnapshotDto ToDto(this McpCatalogSnapshot entity) => CompiledToDto(entity);

    public static McpCatalogSnapshot ToEntity(this CreateMcpCatalogSnapshotDto dto) => new()
    {
        ServiceId = dto.ServiceId,
        DiscoveredAt = dto.DiscoveredAt,
        LastSeenAt = dto.DiscoveredAt,
        Hash = dto.Hash,
        ToolCount = dto.ToolCount,
        PromptCount = dto.PromptCount,
        ResourceCount = dto.ResourceCount,
        ProtocolVersion = Truncate(dto.ProtocolVersion, McpCatalogSnapshotConfiguration.ProtocolVersionLength),
        ServerName = Truncate(dto.ServerName, McpCatalogSnapshotConfiguration.ServerNameLength),
        ServerVersion = Truncate(dto.ServerVersion, McpCatalogSnapshotConfiguration.ServerVersionLength),
        CatalogJson = dto.CatalogJson
    };

    public static McpCatalogChange ToEntity(this CreateMcpCatalogChangeDto dto, Guid serviceId, Guid snapshotId, Guid previousSnapshotId, DateTime detectedAt) => new()
    {
        ServiceId = serviceId,
        SnapshotId = snapshotId,
        PreviousSnapshotId = previousSnapshotId,
        DetectedAt = detectedAt,
        ItemKind = dto.ItemKind,
        ItemName = Truncate(dto.ItemName, McpCatalogChangeConfiguration.ItemNameLength)!,
        ChangeKind = dto.ChangeKind,
        Severity = dto.Severity
    };

    private static string? Truncate(string? value, int length) => value is null || value.Length <= length ? value : value[..length];
}
