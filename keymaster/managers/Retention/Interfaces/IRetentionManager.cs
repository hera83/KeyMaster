using keymaster.Managers.Retention.Dtos;

namespace keymaster.Managers.Retention.Interfaces;

public interface IRetentionManager
{
    /// <summary>
    /// Sletter revisionslog, mailhistorik og driftshistorik (synkroniseringer, løste hændelser, behandlede outbox-hændelser og
    /// MCP-ændringer), der er ældre end opbevaringstiderne under Administration → Generelt. Skriver antallet i revisionsloggen,
    /// når noget er slettet. Overvågningens målinger ryddes af MonitoringManager.
    /// </summary>
    Task<DataRetentionResultDto> RunAsync(CancellationToken cancellationToken = default);
}
