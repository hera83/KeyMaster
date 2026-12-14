namespace keymaster.Repositories.Services.Dtos;

/// <summary>Værdierne i filtrene Gruppe og Ansvarlig, kun fra services brugeren har adgang til.</summary>
public class ServiceFilterOptionsDto
{
    public List<string> Groups { get; set; } = [];
    public List<string> Owners { get; set; } = [];
}
