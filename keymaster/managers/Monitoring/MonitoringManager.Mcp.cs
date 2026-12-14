using System.Diagnostics;
using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Managers.Monitoring.Dtos;
using keymaster.Repositories.McpCatalogSnapshots.Dtos;
using keymaster.Repositories.McpToolTests.Dtos;
using keymaster.Repositories.MonitorChecks.Dtos;
using keymaster.Repositories.Services.Dtos;
using keymaster.Services.McpMonitor;
using keymaster.Services.McpMonitor.Dtos.Catalog;

namespace keymaster.Managers.Monitoring;

/// <summary>MCP-kontrollerne: protokol, katalog og tool-test. Kaldes kun fra MeasureAsync, altså under kontrollens lease.</summary>
public partial class MonitoringManager
{
    /// <summary>Højst så mange tool-tests køres pr. service i én kontrol. De deler kontrollens timeout.</summary>
    public const int MaxToolTestsPerRun = 5;

    private async Task<Measurement> MeasureMcpAsync(ServiceDto service, MonitorCheckDto check, Uri url, string apiKey, CancellationToken cancellationToken)
    {
        var timeout = TimeSpan.FromSeconds(check.TimeoutSeconds);
        switch (check.Kind)
        {
            case MonitorCheckKind.McpProtocol:
            {
                var result = await mcpMonitorService.ProbeAsync(new McpConnection(url, timeout, apiKey), cancellationToken);
                var server = string.Join(' ', new[] { result.ServerName, result.ServerVersion }.Where(x => !string.IsNullOrEmpty(x)));
                var text = $"Protokol {result.ProtocolVersion ?? "ukendt"}{(server.Length > 0 ? $", server {server}" : string.Empty)}.";
                return new Measurement(MonitorRules.EvaluateMcp(result, check.DegradedThresholdMs, text),
                    (long)result.Duration.TotalMilliseconds, result.StatusCode, result.ProtocolVersion);
            }

            case MonitorCheckKind.McpDiscovery:
            {
                var result = await mcpMonitorService.DiscoverAsync(new McpConnection(url, timeout, apiKey), cancellationToken);
                var ms = (long)result.Duration.TotalMilliseconds;
                if (result.Catalog is not { } catalog)
                {
                    // Et katalog, der ikke blev hentet helt, gemmes aldrig, så det kan ikke give falske ændringer (A24).
                    var evaluation = result.Succeeded
                        ? new MonitorEvaluation(MonitorStatus.ProtocolError, MonitorReason.InvalidResponse, "Kataloget kunne ikke hentes.")
                        : MonitorRules.EvaluateMcp(result, check.DegradedThresholdMs, string.Empty);
                    return new Measurement(evaluation, ms, result.StatusCode, result.ProtocolVersion);
                }

                var summary = await SaveCatalogAsync(service, catalog, cancellationToken);
                return new Measurement(MonitorRules.EvaluateMcp(result, check.DegradedThresholdMs, summary), ms, null, result.ProtocolVersion);
            }

            case MonitorCheckKind.McpToolTest:
                return await RunToolTestsAsync(service, check, url, apiKey, cancellationToken);

            default:
                return new Measurement(new(MonitorStatus.Unknown, MonitorReason.CheckFailed, "Ukendt kontrol."));
        }
    }

    /// <summary>
    /// Gemmer kataloget, når det er nyt eller ændret, med ændringerne mod det forrige. Uændret: kun LastSeenAt opdateres.
    /// Det første katalog giver ingen ændringer. Returnerer teksten til målingen.
    /// </summary>
    private async Task<string> SaveCatalogAsync(ServiceDto service, McpCatalogDto catalog, CancellationToken cancellationToken)
    {
        var json = McpMonitorService.SerializeItems(catalog.Items);
        var hash = CanonicalJson.Hash(json);
        var tools = catalog.Items.Count(x => x.Kind == McpCatalogItemKind.Tool);
        var prompts = catalog.Items.Count(x => x.Kind == McpCatalogItemKind.Prompt);
        var resources = catalog.Items.Count(x => x.Kind is McpCatalogItemKind.Resource or McpCatalogItemKind.ResourceTemplate);
        var counts = $"{tools} {(tools == 1 ? "tool" : "tools")}, {prompts} {(prompts == 1 ? "prompt" : "prompts")} og {resources} {(resources == 1 ? "resource" : "resources")}.";

        var latest = await catalogRepository.GetLatestAsync(service.Id, cancellationToken);
        if (latest is not null && latest.Hash == hash && latest.ProtocolVersion == catalog.ProtocolVersion &&
            latest.ServerName == catalog.ServerName && latest.ServerVersion == catalog.ServerVersion)
        {
            await catalogRepository.TouchAsync(latest.Id, Now(), cancellationToken);
            return $"{counts} Ingen ændringer.";
        }

        var changes = latest is null || latest.Hash == hash
            ? []
            : McpCatalogDiff.Compare(McpMonitorService.DeserializeItems(latest.CatalogJson), catalog.Items);
        await catalogRepository.AddAsync(new CreateMcpCatalogSnapshotDto
        {
            ServiceId = service.Id,
            DiscoveredAt = Now(),
            Hash = hash,
            ToolCount = tools,
            PromptCount = prompts,
            ResourceCount = resources,
            ProtocolVersion = catalog.ProtocolVersion,
            ServerName = catalog.ServerName,
            ServerVersion = catalog.ServerVersion,
            CatalogJson = json
        }, latest?.Id, changes, cancellationToken);

        if (latest is null)
        {
            return $"{counts} Første katalog er gemt.";
        }

        var warnings = changes.Count(x => x.Severity == McpChangeSeverity.Warning);
        return changes.Count == 0
            ? $"{counts} Ingen ændringer i tools, prompts eller resources."
            : $"{counts} {changes.Count} {(changes.Count == 1 ? "ændring" : "ændringer")} siden forrige katalog, heraf {warnings} {(warnings == 1 ? "advarsel" : "advarsler")}.";
    }

    /// <summary>
    /// Kører de godkendte tool-tests efter hinanden inden for kontrollens timeout. Et tool kaldes kun, når det seneste
    /// katalog stadig markerer det som read-only og ikke destruktivt (A26). Ellers blokeres testen uden kald.
    /// </summary>
    private async Task<Measurement> RunToolTestsAsync(ServiceDto service, MonitorCheckDto check, Uri url, string apiKey, CancellationToken cancellationToken)
    {
        var tests = (await toolTestRepository.GetByServiceAsync(service.Id, cancellationToken))
            .Where(x => x.Enabled).Take(MaxToolTestsPerRun).ToList();
        if (tests.Count == 0)
        {
            return new Measurement(new(MonitorStatus.NotConfigured, MonitorReason.None, MonitorTargets.NoToolTests));
        }

        var latest = await catalogRepository.GetLatestAsync(service.Id, cancellationToken);
        var items = latest is null ? [] : McpMonitorService.DeserializeItems(latest.CatalogJson);
        var timeout = TimeSpan.FromSeconds(check.TimeoutSeconds);
        var started = Stopwatch.GetTimestamp();
        List<MonitorEvaluation> evaluations = [];

        foreach (var test in tests)
        {
            var tool = items.FirstOrDefault(x => x.Kind == McpCatalogItemKind.Tool && x.Name == test.ToolName);
            var remaining = timeout - Stopwatch.GetElapsedTime(started);
            MonitorEvaluation evaluation;
            long ms = 0;
            if (McpToolSafety.Problem(tool, latest is not null) is { } problem)
            {
                evaluation = new(MonitorStatus.Unknown, MonitorReason.Blocked, $"{test.ToolName} blev ikke kaldt: {problem}");
            }
            else if (remaining < TimeSpan.FromSeconds(1))
            {
                evaluation = new(MonitorStatus.Unknown, MonitorReason.Timeout, $"{test.ToolName} blev ikke kaldt, fordi kontrollens timeout var brugt.");
            }
            else
            {
                var result = await mcpMonitorService.CallToolAsync(new McpConnection(url, remaining, apiKey),
                    new McpToolCall(test.ToolName, test.ArgumentsJson, test.ExpectedText), cancellationToken);
                evaluation = MonitorRules.EvaluateMcpToolTest(result, test.ToolName, check.DegradedThresholdMs);
                ms = (long)result.Duration.TotalMilliseconds;
            }

            evaluations.Add(evaluation);
            await toolTestRepository.RecordRunAsync(test.Id, new McpToolTestRunDto
            {
                RunAt = Now(),
                Status = evaluation.Status,
                Reason = evaluation.Reason,
                Message = SecretRedactor.Redact(evaluation.Message),
                DurationMs = ms
            }, cancellationToken);
        }

        var worst = MonitorRules.Worst([.. evaluations]);
        var passed = evaluations.Count(x => x.IsUp);
        var message = evaluations.Count == 1 ? worst.Message : $"{passed} af {evaluations.Count} tool-tests bestået. {worst.Message}";
        return new Measurement(worst with { Message = message }, (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds);
    }
}
