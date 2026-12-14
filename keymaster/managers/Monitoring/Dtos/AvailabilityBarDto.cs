namespace keymaster.Managers.Monitoring.Dtos;

/// <summary>Tilgængeligheden i én time (eller ét døgn) for en service: KeyController og REST lagt sammen.</summary>
public sealed class AvailabilityBarDto
{
    public DateTime Start { get; init; }
    public int Total { get; init; }
    public int Up { get; init; }
    public int Failed { get; init; }
    public int Unknown { get; init; }

    /// <summary>Andelen oppe af de målinger, der gav et svar (Ukendt tæller ikke med). null uden målinger.</summary>
    public double? Percent => Up + Failed == 0 ? null : 100.0 * Up / (Up + Failed);
}
