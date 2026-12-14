using keymaster.Repositories.RemoteKeys.Dtos;
using keymaster.Repositories.SyncRuns.Dtos;

namespace keymaster.Managers.KeySync.Dtos;

/// <summary>Det, fanen KeyController viser ud over servicen selv: antal nøgler i kopien og de seneste synkroniseringer.</summary>
public class KeyControllerOverviewDto
{
    public RemoteKeyCountsDto Keys { get; set; } = new();
    public List<SyncRunDto> RecentRuns { get; set; } = [];
}
