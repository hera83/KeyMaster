namespace keymaster.Managers.Dashboard.Dtos;

/// <summary>Én periode (time, 6 timer eller døgn) for én grænseflade.</summary>
public class DashboardPointDto
{
    public DateTime Start { get; set; }

    /// <summary>Online og Forringet.</summary>
    public int Up { get; set; }

    /// <summary>Offline, Afvist, Findes ikke og Protokolfejl.</summary>
    public int Failed { get; set; }

    /// <summary>Målinger uden svar, der kan bruges (Ukendt). Tæller ikke med i tilgængeligheden.</summary>
    public int Unknown { get; set; }

    public int Timeouts { get; set; }
    public long SuccessDurationMsSum { get; set; }

    public bool HasMeasurements => Up + Failed > 0;

    public double? Availability => HasMeasurements ? 100.0 * Up / (Up + Failed) : null;

    public double? AverageDurationMs => Up == 0 ? null : (double)SuccessDurationMsSum / Up;
}
