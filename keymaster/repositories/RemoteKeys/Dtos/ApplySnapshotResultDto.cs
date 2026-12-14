namespace keymaster.Repositories.RemoteKeys.Dtos;

/// <summary>Hvad en synkronisering ændrede i kopien.</summary>
public class ApplySnapshotResultDto
{
    public int KeyCount { get; set; }
    public int Added { get; set; }
    public int Updated { get; set; }
    public int Removed { get; set; }
}
