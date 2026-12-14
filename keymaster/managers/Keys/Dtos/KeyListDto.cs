using keymaster.Repositories.KeyMetadataEntries.Dtos;
using keymaster.Repositories.RemoteKeys.Dtos;

namespace keymaster.Managers.Keys.Dtos;

/// <summary>Listen over nøgler og de oprettelser, der venter på afstemning.</summary>
public class KeyListDto
{
    public RemoteKeySearchResultDto Keys { get; set; } = new();
    public List<PendingKeyCreateDto> PendingCreates { get; set; } = [];
}
