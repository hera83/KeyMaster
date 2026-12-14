using keymaster.Repositories.Consumers.Dtos;
using keymaster.Repositories.Services.Dtos;

namespace keymaster.Managers.Keys.Dtos;

/// <summary>Valgmulighederne i formularerne: services, brugeren har adgang til (ikke arkiverede, kun aktive kan få nye nøgler), og alle forbrugere.</summary>
public class KeyFormOptionsDto
{
    public List<ServiceSummaryDto> Services { get; set; } = [];
    public List<ConsumerDto> Consumers { get; set; } = [];
}
