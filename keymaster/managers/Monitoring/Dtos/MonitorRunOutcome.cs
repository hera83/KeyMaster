namespace keymaster.Managers.Monitoring.Dtos;

public enum MonitorRunOutcome
{
    /// <summary>Kontrollen kørte, og resultatet er gemt.</summary>
    Ran,

    /// <summary>En anden kørsel har leasen. Intet er gjort.</summary>
    Busy,

    /// <summary>Kontrollen findes ikke, er ikke forfalden, eller servicen er ikke aktiv. Intet er gemt.</summary>
    Skipped,

    /// <summary>Leasen udløb, før resultatet blev gemt (en anden har overtaget). Intet er gemt.</summary>
    LeaseLost,

    /// <summary>Kørslen blev afbrudt (nedlukning). Leasen er sluppet, og intet er gemt.</summary>
    Cancelled
}
