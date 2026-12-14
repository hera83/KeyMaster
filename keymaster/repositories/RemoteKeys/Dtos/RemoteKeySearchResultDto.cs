namespace keymaster.Repositories.RemoteKeys.Dtos;

public class RemoteKeySearchResultDto
{
    public List<RemoteKeyListItemDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}
