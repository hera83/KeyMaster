using keymaster.Data.Models;
using keymaster.Repositories.MonitorChecks.Dtos;

namespace keymaster.Managers.Monitoring.Dtos;

/// <summary>En kontrol med den status, siderne viser, og den adresse, den kalder.</summary>
public sealed class CheckStatusDto
{
    public MonitorCheckKind Kind { get; init; }

    /// <summary>null, hvis kontrollen ikke er oprettet endnu.</summary>
    public MonitorCheckDto? Check { get; init; }

    public MonitorEvaluation Display { get; init; } = new(MonitorStatus.Unknown, MonitorReason.None, string.Empty);

    /// <summary>Adressen uden query, eller null, når kontrollen ikke er konfigureret.</summary>
    public string? TargetUrl { get; init; }

    /// <summary>Kun REST-testen: om servicen har en overvågningsnøgle i secret store.</summary>
    public bool HasMonitorKey { get; init; }
}
