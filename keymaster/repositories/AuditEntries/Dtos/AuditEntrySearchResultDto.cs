namespace keymaster.Repositories.AuditEntries.Dtos;

public class AuditEntrySearchResultDto
{
    public List<AuditEntryDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}
