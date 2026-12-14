namespace keymaster.Infrastructure.Outbound;

public enum OutboundProbeOutcome
{
    /// <summary>Adressen er tilladt, og serveren svarede (uanset statuskode).</summary>
    Reached,

    /// <summary>OutboundPolicy blokerede adressen, eller svaret var en omdirigering.</summary>
    Blocked,

    /// <summary>Adressen er tilladt, men forbindelsen mislykkedes (DNS, forbindelse, TLS eller timeout).</summary>
    Failed
}
