namespace keymaster.Repositories.Services.Dtos;

public class ServiceSearchResultDto
{
    public List<ServiceListItemDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}
