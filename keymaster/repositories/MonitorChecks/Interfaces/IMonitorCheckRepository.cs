using keymaster.Data.Models;
using keymaster.Repositories.MonitorChecks.Dtos;

namespace keymaster.Repositories.MonitorChecks.Interfaces;

/// <summary>Overvågningens kontroller (MonitorChecks), målinger (MonitorResults) og aggregater (MonitorAggregates).</summary>
public interface IMonitorCheckRepository
{
    /// <summary>Id'erne på services, der mangler mindst én af de kontroller, der findes (kindCount), højst limit.</summary>
    Task<List<Guid>> GetServiceIdsMissingChecksAsync(int kindCount, int limit, CancellationToken cancellationToken = default);

    /// <summary>Opretter de kontroller, der ikke findes i forvejen (ServiceId og Kind). Antallet, der blev oprettet.</summary>
    Task<int> AddMissingAsync(IReadOnlyCollection<NewMonitorCheckDto> checks, CancellationToken cancellationToken = default);

    Task<MonitorCheckDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Servicens kontroller sorteret efter slags.</summary>
    Task<List<MonitorCheckDto>> GetByServiceAsync(Guid serviceId, CancellationToken cancellationToken = default);

    /// <summary>Kontrollerne for flere services (fx én side i en liste).</summary>
    Task<List<MonitorCheckDto>> GetByServicesAsync(IReadOnlyCollection<Guid> serviceIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Kontroller, der skal køre: slået til, servicen er aktiv, NextRunAt er passeret, og leasen er fri eller udløbet.
    /// Sorteret efter NextRunAt, højst limit.
    /// </summary>
    Task<List<Guid>> GetDueIdsAsync(DateTime now, int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tager kontrollens lease atomisk (ExecuteUpdate med betingelsen i WHERE). Med ignoreSchedule (Kør test nu) gælder
    /// kun leasen, ellers skal kontrollen også være slået til og forfalden. False, hvis en anden har den.
    /// </summary>
    Task<bool> TryClaimAsync(Guid id, string owner, DateTime now, DateTime leaseUntil, bool ignoreSchedule, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gemmer resultatet på kontrollen, planlægger næste kørsel og slipper leasen, og gemmer målingen, når Record er true.
    /// Alt i én transaktion og kun, hvis owner stadig har leasen. False, hvis leasen er tabt (intet gemmes).
    /// </summary>
    Task<bool> CompleteAsync(Guid id, string owner, CompleteMonitorCheckDto dto, CancellationToken cancellationToken = default);

    /// <summary>Slipper leasen uden at gemme noget (fx ved nedlukning), hvis owner har den.</summary>
    Task<bool> ReleaseAsync(Guid id, string owner, CancellationToken cancellationToken = default);

    /// <summary>Gemmer Kontrolindstillinger. nextRunAt flytter næste kørsel (fx når intervallet ændres). null, hvis kontrollen ikke findes.</summary>
    Task<MonitorCheckDto?> UpdateSettingsAsync(Guid id, MonitorCheckSettingsDto dto, DateTime? nextRunAt, CancellationToken cancellationToken = default);

    /// <summary>Servicens seneste målinger (evt. kun én slags), nyeste først, højst count.</summary>
    Task<List<MonitorResultDto>> GetRecentResultsAsync(Guid serviceId, MonitorCheckKind? kind, int count, CancellationToken cancellationToken = default);

    /// <summary>Tidspunktet for den ældste måling, eller null.</summary>
    Task<DateTime?> GetEarliestResultAtAsync(CancellationToken cancellationToken = default);

    /// <summary>Starten af det nyeste aggregat for perioden, eller null.</summary>
    Task<DateTime?> GetLatestAggregateStartAsync(MonitorPeriod period, CancellationToken cancellationToken = default);

    /// <summary>Tæller målingerne i timen [hourStart, hourStart + 1 time) pr. kontrol (i databasen).</summary>
    Task<List<MonitorAggregateDto>> SummarizeHourAsync(DateTime hourStart, CancellationToken cancellationToken = default);

    /// <summary>Lægger timeaggregaterne i døgnet [dayStart, dayStart + 1 døgn) sammen pr. kontrol (i databasen).</summary>
    Task<List<MonitorAggregateDto>> SummarizeDayAsync(DateTime dayStart, CancellationToken cancellationToken = default);

    /// <summary>Erstatter alle aggregater for perioden og starttidspunktet med aggregates i én transaktion.</summary>
    Task ReplaceAggregatesAsync(MonitorPeriod period, DateTime periodStart, IReadOnlyCollection<MonitorAggregateDto> aggregates, CancellationToken cancellationToken = default);

    /// <summary>Aggregater for servicerne og perioden fra og med from, sorteret efter tid.</summary>
    Task<List<MonitorAggregateDto>> GetAggregatesAsync(IReadOnlyCollection<Guid> serviceIds, MonitorPeriod period, DateTime from, CancellationToken cancellationToken = default);

    /// <summary>Sletter målinger fra før before. Antallet.</summary>
    Task<int> DeleteResultsBeforeAsync(DateTime before, CancellationToken cancellationToken = default);

    /// <summary>Sletter aggregater for perioden, der starter før before. Antallet.</summary>
    Task<int> DeleteAggregatesBeforeAsync(MonitorPeriod period, DateTime before, CancellationToken cancellationToken = default);
}
