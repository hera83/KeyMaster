using keymaster.Data.Models;

namespace keymaster.Repositories.Services.Dtos;

/// <summary>Felterne, der gemmes ved registrering og rettelse. Tomme URL'er for REST og MCP betyder, at grænsefladen ikke findes.</summary>
public class SaveServiceDto
{
    public string Name { get; set; } = string.Empty;
    public ServiceEnvironment Environment { get; set; }
    public string? Group { get; set; }
    public string? Description { get; set; }
    public string? OwnerName { get; set; }
    public string? OwnerEmail { get; set; }
    public string? Version { get; set; }
    public ServiceProjectType ProjectType { get; set; }
    public string? BaseUrl { get; set; }
    public string? OpenApiUrl { get; set; }
    public string KeyControllerUrl { get; set; } = string.Empty;
    public string? RestUrl { get; set; }
    public string? McpUrl { get; set; }
}
