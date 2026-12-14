using keymaster.Data.Models;
using keymaster.Managers.KeySync.Dtos;

namespace keymaster.Managers.KeySync.Interfaces;

public interface IKeySyncManager
{
    /// <summary>
    /// Tester Master Key mod servicens KeyController med GetAll (kun læsning) og gemmer resultatet på servicen.
    /// Lykkes testen for en Kladde, bliver den Aktiv og synkroniseres med det samme. Skriver i revisionsloggen.
    /// </summary>
    Task<MasterKeyTestResultDto> TestMasterKeyAsync(Guid serviceId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Synkroniserer servicens nøgler med en lease pr. service, så to synkroniseringer aldrig kører samtidig.
    /// Kun et komplet svar skrives. Ved fejl bevares kopien og markeres forældet, og intet slettes.
    /// Manuelle synkroniseringer og fejl skrives i revisionsloggen.
    /// </summary>
    Task<KeySyncResultDto> SyncAsync(Guid serviceId, SyncTrigger trigger, CancellationToken cancellationToken = default);

    /// <summary>Synkroniserer de aktive services, der ikke er forsøgt inden for intervallet (højst limit). Antal forsøgte.</summary>
    Task<int> SyncDueAsync(TimeSpan interval, int limit, CancellationToken cancellationToken = default);

    Task<KeyControllerOverviewDto> GetOverviewAsync(Guid serviceId, int recentRuns, CancellationToken cancellationToken = default);
}
