namespace keymaster.Managers.Documentation.Dtos;

public class RefreshOpenApiResultDto
{
    public RefreshOpenApiResult Result { get; set; }

    /// <summary>Fejlen fra hentningen (redigeret), når Result er Failed.</summary>
    public string? Message { get; set; }

    public int OperationCount { get; set; }
}
