namespace keymaster.Managers.Monitoring.Dtos;

/// <summary>Hvad aggregering og oprydning gjorde i én kørsel.</summary>
public sealed class RetentionResultDto
{
    public int HoursAggregated { get; init; }
    public int DaysAggregated { get; init; }
    public int ResultsDeleted { get; init; }
    public int AggregatesDeleted { get; init; }
}
