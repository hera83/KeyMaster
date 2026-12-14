namespace keymaster.Repositories.RemoteKeys.Dtos;

/// <summary>Antal nøgler i kopien for én service.</summary>
public class RemoteKeyCountsDto
{
    public int Present { get; set; }
    public int Active { get; set; }
    public int Removed { get; set; }
}
