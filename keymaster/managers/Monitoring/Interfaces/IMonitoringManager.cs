using keymaster.Data.Models;
using keymaster.Managers.Monitoring.Dtos;
using keymaster.Repositories.MonitorChecks.Dtos;

namespace keymaster.Managers.Monitoring.Interfaces;

/// <summary>Overvågningen: planlægning, kørsel, status, kontrolindstillinger, aggregering og oprydning.</summary>
public interface IMonitoringManager
{
    /// <summary>Opretter de manglende kontroller med standardindstillinger for højst limit services. Antal oprettede kontroller.</summary>
    Task<int> EnsureChecksAsync(int limit, CancellationToken cancellationToken = default);

    /// <summary>Forfaldne kontroller (højst limit), som baggrundsjobbet skal køre.</summary>
    Task<List<DueCheckDto>> GetDueAsync(int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tager kontrollens lease og kører den, gemmer resultatet og planlægger næste kørsel. En kørsel, der ikke blev til noget
    /// (afbrudt, tabt lease), gemmer intet og tæller aldrig som succes. manual (Kør test nu) ignorerer planen og flytter den ikke.
    /// </summary>
    Task<MonitorRunResultDto> RunAsync(Guid checkId, string owner, bool manual, CancellationToken cancellationToken = default);

    /// <summary>
    /// Kør test nu: kører servicens kontroller, der er slået til, med det samme og skriver i revisionsloggen. Med kinds køres
    /// kun de slags (fx MCP-kontrollerne fra Kør MCP-test).
    /// </summary>
    Task<RunChecksResultDto> RunNowAsync(Guid serviceId, IReadOnlyCollection<MonitorCheckKind>? kinds = null, CancellationToken cancellationToken = default);

    /// <summary>Gemmer baggrundsjobbets hjerteslag.</summary>
    Task BeatAsync(string instance, DateTime startedAt, CancellationToken cancellationToken = default);

    Task<WorkerStatusDto> GetWorkerStatusAsync(CancellationToken cancellationToken = default);

    Task<MonitoringOverviewDto> GetOverviewAsync(MonitoringOverviewQueryDto query, CancellationToken cancellationToken = default);

    /// <summary>Alt om én services overvågning, eller null, hvis servicen ikke findes.</summary>
    Task<ServiceMonitoringDto?> GetServiceMonitoringAsync(Guid serviceId, CancellationToken cancellationToken = default);

    /// <summary>Grænsefladernes status for flere services (servicelisten). Ukendte id'er springes over.</summary>
    Task<Dictionary<Guid, InterfaceStatusDto>> GetInterfaceStatusesAsync(IReadOnlyCollection<Guid> serviceIds, CancellationToken cancellationToken = default);

    /// <summary>Gemmer Kontrolindstillinger for én kontrol og skriver ændringen i revisionsloggen.</summary>
    Task<UpdateCheckSettingsResultDto> UpdateCheckSettingsAsync(Guid serviceId, MonitorCheckKind kind, MonitorCheckSettingsDto settings, CancellationToken cancellationToken = default);

    /// <summary>Tæller målingerne pr. time og døgn (højst MaxHoursPerRun timer bagud) og sletter efter retention.</summary>
    Task<RetentionResultDto> AggregateAndCleanAsync(CancellationToken cancellationToken = default);
}
