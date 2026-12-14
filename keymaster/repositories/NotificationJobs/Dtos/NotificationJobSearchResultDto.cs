namespace keymaster.Repositories.NotificationJobs.Dtos;

public class NotificationJobSearchResultDto
{
    public List<NotificationJobDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}
