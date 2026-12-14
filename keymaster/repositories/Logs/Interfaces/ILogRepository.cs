using keymaster.Repositories.Logs.Dtos;

namespace keymaster.Repositories.Logs.Interfaces;

public interface ILogRepository
{
    Task<LogSearchResultDto> SearchAsync(SearchLogsDto search, CancellationToken cancellationToken = default);
}
