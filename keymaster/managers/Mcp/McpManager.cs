using System.Text.Json;
using keymaster.Data.Configurations;
using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Audit;
using keymaster.Managers.Mcp.Dtos;
using keymaster.Managers.Mcp.Interfaces;
using keymaster.Managers.Monitoring;
using keymaster.Repositories.McpCatalogSnapshots.Dtos;
using keymaster.Repositories.McpCatalogSnapshots.Interfaces;
using keymaster.Repositories.McpToolTests.Dtos;
using keymaster.Repositories.McpToolTests.Interfaces;
using keymaster.Repositories.Services.Dtos;
using keymaster.Repositories.Services.Interfaces;
using keymaster.Services.McpMonitor;

namespace keymaster.Managers.Mcp;

/// <summary>
/// MCP-kataloget og tilladelseslisten. Kun tools, som det seneste komplette katalog markerer som read-only og ikke
/// destruktive, kan godkendes (McpToolSafety), og overvågningen kontrollerer det igen før hvert kald.
/// </summary>
public class McpManager(
    IServiceRepository serviceRepository,
    IMcpCatalogSnapshotRepository catalogRepository,
    IMcpToolTestRepository toolTestRepository,
    IAuditTrail auditTrail,
    TimeProvider timeProvider) : IMcpManager
{
    /// <summary>Højst så mange tool-tests pr. service (de deler kontrollens timeout).</summary>
    public const int MaxToolTests = MonitoringManager.MaxToolTestsPerRun;

    public const int MaxChanges = 200;

    public async Task<McpCatalogOverviewDto?> GetCatalogAsync(Guid serviceId, CancellationToken cancellationToken = default)
    {
        if (await serviceRepository.GetByIdAsync(serviceId, cancellationToken) is null)
        {
            return null;
        }

        var snapshot = await catalogRepository.GetLatestAsync(serviceId, cancellationToken);
        var since = Now().AddDays(-30);
        var changes = (await catalogRepository.GetChangesAsync(serviceId, MaxChanges, cancellationToken)).Where(x => x.DetectedAt >= since).ToList();
        var items = snapshot is null ? [] : McpMonitorService.DeserializeItems(snapshot.CatalogJson);
        if (snapshot is not null)
        {
            snapshot.CatalogJson = string.Empty;
        }

        return new McpCatalogOverviewDto
        {
            Snapshot = snapshot,
            Items = items,
            ToolTests = await toolTestRepository.GetByServiceAsync(serviceId, cancellationToken),
            ChangesLast30Days = changes.Count,
            WarningsLast30Days = changes.Count(x => x.Severity == McpChangeSeverity.Warning)
        };
    }

    public async Task<McpToolDetailsDto?> GetToolAsync(Guid serviceId, string toolName, CancellationToken cancellationToken = default)
    {
        if (await serviceRepository.GetByIdAsync(serviceId, cancellationToken) is null)
        {
            return null;
        }

        var snapshot = await catalogRepository.GetLatestAsync(serviceId, cancellationToken);
        var tool = snapshot is null
            ? null
            : McpMonitorService.DeserializeItems(snapshot.CatalogJson).FirstOrDefault(x => x.Kind == McpCatalogItemKind.Tool && x.Name == toolName);
        var toolTest = await toolTestRepository.GetAsync(serviceId, toolName, cancellationToken);
        if (tool is null && toolTest is null)
        {
            return null;
        }

        return new McpToolDetailsDto
        {
            Tool = tool,
            HasCatalog = snapshot is not null,
            DiscoveredAt = snapshot?.DiscoveredAt,
            SafetyProblem = McpToolSafety.Problem(tool, snapshot is not null),
            ToolTest = toolTest
        };
    }

    public async Task<List<McpCatalogChangeDto>> GetChangesAsync(Guid serviceId, CancellationToken cancellationToken = default) =>
        await catalogRepository.GetChangesAsync(serviceId, MaxChanges, cancellationToken);

    public async Task<ToolTestResultDto> ApproveToolTestAsync(Guid serviceId, ApproveToolTestDto dto, CancellationToken cancellationToken = default)
    {
        var service = await serviceRepository.GetByIdAsync(serviceId, cancellationToken);
        if (service is null)
        {
            return new ToolTestResultDto { Result = ToolTestResult.NotFound };
        }

        var details = await GetToolAsync(serviceId, dto.ToolName, cancellationToken);
        if (details?.Tool is null)
        {
            return new ToolTestResultDto { Result = ToolTestResult.NotFound };
        }

        if (details.SafetyProblem is { } problem)
        {
            await auditTrail.RecordAsync(Record(service, AuditActions.McpToolTestApproved, AuditResult.Denied,
                $"Tool: {dto.ToolName}. Afvist: {problem}"), cancellationToken);
            return new ToolTestResultDto { Result = ToolTestResult.NotSafe, Message = problem };
        }

        var (arguments, argumentsError) = NormalizeArguments(dto.ArgumentsJson);
        if (argumentsError is not null)
        {
            return new ToolTestResultDto { Result = ToolTestResult.Invalid, Message = argumentsError };
        }

        var expected = string.IsNullOrWhiteSpace(dto.ExpectedText) ? null : dto.ExpectedText.Trim();
        if (expected is { Length: > McpToolTestConfiguration.ExpectedTextLength })
        {
            return new ToolTestResultDto { Result = ToolTestResult.Invalid, Message = $"Den forventede tekst må højst være {McpToolTestConfiguration.ExpectedTextLength} tegn." };
        }

        if (expected is not null && SecretRedactor.Redact(expected) != expected)
        {
            return new ToolTestResultDto { Result = ToolTestResult.Invalid, Message = "Den forventede tekst ligner en nøgle eller adgangskode. Brug en tekst uden hemmeligheder." };
        }

        var existing = await toolTestRepository.GetByServiceAsync(serviceId, cancellationToken);
        if (details.ToolTest is null && existing.Count >= MaxToolTests)
        {
            return new ToolTestResultDto { Result = ToolTestResult.LimitReached, Message = $"Servicen har allerede {MaxToolTests} tool-tests. Fjern en, før du godkender en ny." };
        }

        await toolTestRepository.SaveAsync(new SaveMcpToolTestDto
        {
            ServiceId = serviceId,
            ToolName = dto.ToolName,
            ArgumentsJson = arguments!,
            ExpectedText = expected,
            ApprovedBy = dto.ApprovedBy,
            ApprovedAt = Now()
        }, cancellationToken);

        var changes = details.ToolTest is null
            ? $"Tool: {dto.ToolName}. Argumenter: {arguments}. Forventet tekst: {expected ?? "(ingen)"}"
            : AuditChanges.Describe(
                ("Argumenter", details.ToolTest.ArgumentsJson, arguments),
                ("Forventet tekst", details.ToolTest.ExpectedText, expected)) is { } diff
                ? $"Tool: {dto.ToolName}. Godkendt igen. {diff}"
                : $"Tool: {dto.ToolName}. Godkendt igen uden ændringer.";
        await auditTrail.RecordAsync(Record(service, AuditActions.McpToolTestApproved, AuditResult.Success, changes), cancellationToken);
        return new ToolTestResultDto { Result = ToolTestResult.Success };
    }

    public async Task<ToolTestResult> RemoveToolTestAsync(Guid serviceId, string toolName, CancellationToken cancellationToken = default)
    {
        var service = await serviceRepository.GetByIdAsync(serviceId, cancellationToken);
        if (service is null || !await toolTestRepository.DeleteAsync(serviceId, toolName, cancellationToken))
        {
            return ToolTestResult.NotFound;
        }

        await auditTrail.RecordAsync(Record(service, AuditActions.McpToolTestRemoved, AuditResult.Success, $"Tool: {toolName}"), cancellationToken);
        return ToolTestResult.Success;
    }

    /// <summary>Argumenterne som kompakt JSON-objekt. Fejlteksten vises i formularen.</summary>
    public static (string? Json, string? Error) NormalizeArguments(string? argumentsJson)
    {
        var text = string.IsNullOrWhiteSpace(argumentsJson) ? "{}" : argumentsJson.Trim();
        try
        {
            using var document = JsonDocument.Parse(text);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return (null, "Argumenterne skal være et JSON-objekt, fx {} eller {\"id\": \"…\"}.");
            }

            var json = JsonSerializer.Serialize(document.RootElement);
            if (json.Length > McpToolTestConfiguration.ArgumentsLength)
            {
                return (null, $"Argumenterne må højst fylde {McpToolTestConfiguration.ArgumentsLength} tegn.");
            }

            return SecretRedactor.Redact(json) != json
                ? (null, "Argumenterne ligner en nøgle, et token eller en adgangskode. Tool-tests må ikke indeholde hemmeligheder.")
                : (json, null);
        }
        catch (JsonException)
        {
            return (null, "Argumenterne er ikke gyldig JSON.");
        }
    }

    private DateTime Now() => timeProvider.GetUtcNow().UtcDateTime;

    private static AuditRecord Record(ServiceDto service, string action, AuditResult result, string changes) => new()
    {
        Action = action,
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
