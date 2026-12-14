using System.Linq.Expressions;
using keymaster.Data.Configurations;
using keymaster.Data.Models;
using keymaster.Repositories.McpToolTests.Dtos;

namespace keymaster.Repositories.McpToolTests.Mappers;

public static class McpToolTestMapper
{
    public static readonly Expression<Func<McpToolTest, McpToolTestDto>> ToDtoExpression = x => new McpToolTestDto
    {
        Id = x.Id,
        ServiceId = x.ServiceId,
        ToolName = x.ToolName,
        ArgumentsJson = x.ArgumentsJson,
        ExpectedText = x.ExpectedText,
        Enabled = x.Enabled,
        ApprovedBy = x.ApprovedBy,
        ApprovedAt = x.ApprovedAt,
        LastRunAt = x.LastRunAt,
        LastStatus = x.LastStatus,
        LastReason = x.LastReason,
        LastMessage = x.LastMessage,
        LastDurationMs = x.LastDurationMs
    };

    private static readonly Func<McpToolTest, McpToolTestDto> CompiledToDto = ToDtoExpression.Compile();

    public static McpToolTestDto ToDto(this McpToolTest entity) => CompiledToDto(entity);

    public static McpToolTest ToEntity(this SaveMcpToolTestDto dto) => new()
    {
        ServiceId = dto.ServiceId,
        ToolName = dto.ToolName
    };

    /// <summary>Godkendelsen. Det seneste resultat nulstilles, fordi argumenterne kan være ændret.</summary>
    public static void ApplyTo(this SaveMcpToolTestDto dto, McpToolTest entity)
    {
        entity.ArgumentsJson = dto.ArgumentsJson;
        entity.ExpectedText = string.IsNullOrEmpty(dto.ExpectedText) ? null : dto.ExpectedText;
        entity.Enabled = true;
        entity.ApprovedBy = Truncate(dto.ApprovedBy, McpToolTestConfiguration.ApprovedByLength);
        entity.ApprovedAt = dto.ApprovedAt;
        entity.LastRunAt = null;
        entity.LastStatus = null;
        entity.LastReason = null;
        entity.LastMessage = null;
        entity.LastDurationMs = null;
    }

    public static string Truncate(string value, int length) => value.Length <= length ? value : value[..length];
}
