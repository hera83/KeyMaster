using keymaster.Data.Models;

namespace keymaster.Repositories.Services.Dtos;

public class ServiceEndpointDto
{
    public ServiceEndpointKind Kind { get; set; }
    public string Url { get; set; } = string.Empty;
    public bool Enabled { get; set; }
    public int? TimeoutSeconds { get; set; }
    public int? ExpectedStatus { get; set; }
}
