using System.Text.Encodings.Web;
using System.Text.Json;
using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Managers.Keys.Dtos;
using keymaster.Managers.Mcp;
using keymaster.Managers.Mcp.Dtos;
using keymaster.Managers.Monitoring;
using keymaster.Managers.Monitoring.Dtos;
using keymaster.Repositories.McpCatalogSnapshots.Dtos;
using keymaster.Repositories.McpToolTests.Dtos;
using keymaster.Repositories.Services.Dtos;
using keymaster.Services.McpMonitor.Dtos.Catalog;
using keymaster.ViewModels.Services;
using keymaster.ViewModels.Shared;

namespace keymaster.ViewModels.Monitoring;

/// <summary>Fanen MCP, Inspicér MCP-tool og Katalogændringer.</summary>
public static partial class MonitoringViewModelMapper
{
    /// <summary>Beskrivelser forkortes til så mange tegn i tabellerne. Hele teksten står på siden Inspicér.</summary>
    public const int ShortDescriptionLength = 160;

    private static readonly JsonSerializerOptions PrettyJson = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static McpMonitoringViewModel ToMcpMonitoringViewModel(
        this ServiceMonitoringDto dto, McpCatalogOverviewDto catalog, bool canOperate, bool isAdministrator, MonitorKeyDto? monitorKey,
        string? returnUrl)
    {
        var approved = catalog.ToolTests.Select(x => x.ToolName).ToHashSet(StringComparer.Ordinal);
        var snapshot = catalog.Snapshot;
        return new McpMonitoringViewModel
        {
            Header = dto.Service.ToServiceHeaderViewModel(),
            Worker = dto.Worker.ToWorkerBannerViewModel(),
            McpUrl = dto.Service.UrlFor(ServiceEndpointKind.Mcp),
            Mcp = dto.Interfaces.Mcp.ToStatusViewModel(),
            Protocol = dto.Checks.First(x => x.Kind == MonitorCheckKind.McpProtocol).ToCheckRowViewModel(),
            Discovery = dto.Checks.First(x => x.Kind == MonitorCheckKind.McpDiscovery).ToCheckRowViewModel(),
            ToolTest = dto.Checks.First(x => x.Kind == MonitorCheckKind.McpToolTest).ToCheckRowViewModel(),
            HasMonitorKey = dto.Service.CredentialFor(ServiceCredentialPurpose.Monitor) is not null,
            MonitorKeyRejected = dto.Checks.Any(x => (x.Kind is MonitorCheckKind.McpProtocol or MonitorCheckKind.McpDiscovery or MonitorCheckKind.McpToolTest) &&
                                                     x.Display.Status == MonitorStatus.Unauthorized),
            MonitorKey = dto.Service.ToMonitorKeyActionViewModel(monitorKey, isAdministrator, returnUrl),
            HasCatalog = snapshot is not null,
            CatalogDiscoveredAt = snapshot?.DiscoveredAt.AsUtc(),
            CatalogLastSeenAt = snapshot?.LastSeenAt.AsUtc(),
            ProtocolVersion = snapshot?.ProtocolVersion ?? "–",
            ServerText = snapshot is null ? "–" : ServerText(snapshot),
            ToolCount = snapshot?.ToolCount ?? 0,
            PromptCount = snapshot?.PromptCount ?? 0,
            ResourceCount = snapshot?.ResourceCount ?? 0,
            ChangesLast30Days = catalog.ChangesLast30Days,
            WarningsLast30Days = catalog.WarningsLast30Days,
            Tools = [.. catalog.Items.Where(x => x.Kind == McpCatalogItemKind.Tool).Select(x => x.ToMcpToolRowViewModel(approved.Contains(x.Name)))],
            Prompts = [.. catalog.Items.Where(x => x.Kind == McpCatalogItemKind.Prompt).Select(ToMcpItemRowViewModel)],
            Resources = [.. catalog.Items.Where(x => x.Kind is McpCatalogItemKind.Resource or McpCatalogItemKind.ResourceTemplate).Select(ToMcpItemRowViewModel)],
            ToolTests = [.. catalog.ToolTests.Select(ToMcpToolTestRowViewModel)],
            MaxToolTests = McpManager.MaxToolTests,
            Results = [.. dto.RecentResults.Where(x => MonitorDefaults.IsMcp(x.Kind)).Select(ToResultRowViewModel)],
            IsActive = dto.Service.Status == ServiceStatus.Active,
            CanOperate = canOperate,
            IsAdministrator = isAdministrator
        };
    }

    public static McpToolRowViewModel ToMcpToolRowViewModel(this McpCatalogItemDto item, bool approved)
    {
        var safe = McpToolSafety.Problem(item, hasCatalog: true) is null;
        var (text, tone) = (approved, safe) switch
        {
            (true, true) => ("Godkendt", "green"),
            (true, false) => ("Godkendt, men blokeret", "red"),
            (false, true) => ("Kan godkendes", "gray"),
            _ => ("Nej, kan ændre data", "gray")
        };
        return new McpToolRowViewModel
        {
            Name = item.Name,
            Title = item.Title,
            Description = Shorten(item.Description),
            IsSafe = safe,
            IsApproved = approved,
            SafeText = text,
            SafeTone = tone
        };
    }

    public static McpItemRowViewModel ToMcpItemRowViewModel(this McpCatalogItemDto item) => new()
    {
        Name = item.Name,
        KindText = item.Kind.GetDisplayName(),
        Title = item.Title ?? item.Label,
        Description = Shorten(item.Description),
        MimeType = item.MimeType
    };

    public static McpToolTestRowViewModel ToMcpToolTestRowViewModel(this McpToolTestDto dto) => new()
    {
        ToolName = dto.ToolName,
        ArgumentsJson = dto.ArgumentsJson,
        ExpectedText = dto.ExpectedText,
        Enabled = dto.Enabled,
        ApprovedBy = dto.ApprovedBy,
        ApprovedAt = dto.ApprovedAt.AsUtc(),
        LastRunAt = dto.LastRunAt?.AsUtc(),
        Status = dto.LastStatus is { } status
            ? new MonitorEvaluation(status, dto.LastReason ?? MonitorReason.None, dto.LastMessage ?? string.Empty).ToStatusViewModel()
            : new MonitorEvaluation(MonitorStatus.Unknown, MonitorReason.None, "Ikke kørt endnu.").ToStatusViewModel(),
        LastDurationText = dto.LastDurationMs is { } ms ? $"{ms} ms" : "–"
    };

    public static McpToolMonitoringViewModel ToMcpToolMonitoringViewModel(
        this McpToolDetailsDto dto, ServiceDto service, string toolName, bool isAdministrator, ApproveToolTestFormViewModel? form = null)
    {
        var tool = dto.Tool;
        return new McpToolMonitoringViewModel
        {
            Header = service.ToServiceHeaderViewModel(),
            ToolName = toolName,
            InCatalog = tool is not null,
            DiscoveredAt = dto.DiscoveredAt?.AsUtc(),
            Title = tool?.Title,
            Description = tool?.Description,
            InputSchema = Pretty(tool?.InputSchema) ?? "–",
            OutputSchema = Pretty(tool?.OutputSchema),
            ReadOnlyText = Hint(tool?.ReadOnlyHint),
            DestructiveText = Hint(tool?.DestructiveHint),
            IdempotentText = Hint(tool?.IdempotentHint),
            OpenWorldText = Hint(tool?.OpenWorldHint),
            SafetyProblem = dto.SafetyProblem,
            ToolTest = dto.ToolTest?.ToMcpToolTestRowViewModel(),
            Form = form ?? new ApproveToolTestFormViewModel
            {
                ToolName = toolName,
                ArgumentsJson = Pretty(dto.ToolTest?.ArgumentsJson) ?? "{}",
                ExpectedText = dto.ToolTest?.ExpectedText
            },
            IsAdministrator = isAdministrator
        };
    }

    public static ApproveToolTestDto ToApproveToolTestDto(this ApproveToolTestFormViewModel form, string approvedBy) => new()
    {
        ToolName = form.ToolName,
        ArgumentsJson = form.ArgumentsJson,
        ExpectedText = form.ExpectedText,
        ApprovedBy = approvedBy
    };

    public static McpChangesMonitoringViewModel ToMcpChangesMonitoringViewModel(this List<McpCatalogChangeDto> changes, ServiceDto service) => new()
    {
        Header = service.ToServiceHeaderViewModel(),
        Changes = [.. changes.Select(x => new McpChangeRowViewModel
        {
            DetectedAt = x.DetectedAt.AsUtc(),
            KindText = x.ItemKind.GetDisplayName(),
            Name = x.ItemName,
            ChangeText = x.ChangeKind.GetDisplayName(),
            SeverityText = x.Severity.GetDisplayName(),
            SeverityTone = x.Severity == McpChangeSeverity.Warning ? "amber" : "gray",
            IsTool = x.ItemKind == McpCatalogItemKind.Tool
        })]
    };

    /// <summary>Beskeden efter Godkend som tool-test, når den ikke lykkedes.</summary>
    public static string ToToolTestMessage(this ToolTestResultDto result) => result.Result switch
    {
        ToolTestResult.NotSafe => $"Tool'et kan ikke godkendes: {result.Message}",
        ToolTestResult.Invalid or ToolTestResult.LimitReached => result.Message ?? "Tool-testen kunne ikke gemmes.",
        ToolTestResult.NotFound => "Tool'et findes ikke i det seneste katalog.",
        _ => "Tool-testen er godkendt."
    };

    private static string ServerText(McpCatalogSnapshotDto snapshot) =>
        string.Join(' ', new[] { snapshot.ServerName, snapshot.ServerVersion }.Where(x => !string.IsNullOrWhiteSpace(x))) is { Length: > 0 } text
            ? text
            : "–";

    private static string Shorten(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var line = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return line.Length <= ShortDescriptionLength ? line : line[..ShortDescriptionLength].TrimEnd() + "…";
    }

    private static string Hint(bool? value) => value switch
    {
        true => "Ja",
        false => "Nej",
        null => "Ikke angivet"
    };

    /// <summary>JSON med indrykning til visning. Ugyldig JSON vises, som den er.</summary>
    private static string? Pretty(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            return JsonSerializer.Serialize(document.RootElement, PrettyJson);
        }
        catch (JsonException)
        {
            return json;
        }
    }
}
