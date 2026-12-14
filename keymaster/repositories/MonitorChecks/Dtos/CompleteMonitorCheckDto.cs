using keymaster.Data.Models;

namespace keymaster.Repositories.MonitorChecks.Dtos;

/// <summary>Resultatet af en kørsel, der gemmes på kontrollen og (når Record er true) som en måling.</summary>
public class CompleteMonitorCheckDto
{
    public DateTime StartedAt { get; set; }
    public long DurationMs { get; set; }
    public MonitorStatus Status { get; set; }
    public MonitorReason Reason { get; set; }
    public int? HttpStatus { get; set; }
    public string? Message { get; set; }
    public string? ProtocolVersion { get; set; }
    public DateTime? CertificateNotAfter { get; set; }
    public bool Manual { get; set; }
    public DateTime NextRunAt { get; set; }

    /// <summary>False: kontrollen er ikke konfigureret, så der er intet at måle. Kun planen og status opdateres.</summary>
    public bool Record { get; set; } = true;

    /// <summary>Online eller Forringet: nulstiller fejl i træk og sætter LastSuccessAt.</summary>
    public bool IsUp { get; set; }

    /// <summary>Grænsefladen var nede: tæller fejl i træk op.</summary>
    public bool IsDown { get; set; }
}
