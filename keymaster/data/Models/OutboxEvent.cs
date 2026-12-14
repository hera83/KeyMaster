namespace keymaster.Data.Models;

/// <summary>
/// En hændelse, der skal sendes som notifikation. Skrives i samme transaktion som ændringen af hændelsen, så intet går tabt
/// eller sendes for en ændring, der ikke blev gemt. Nøglernes hændelser (fornyet og tilbagekaldt) skrives af KeyManager efter servicens svar. DedupKey er unik (fx "{hændelse}:IncidentOpened"), så hver hændelse
/// højst giver én første notifikation, én eskalering og én raskmelding. Behandles af notifikationerne (step 14).
/// </summary>
public class OutboxEvent : EntityBase
{
    public OutboxEventType Type { get; set; }
    public Guid? IncidentId { get; set; }
    public Incident? Incident { get; set; }
    public Guid? ServiceId { get; set; }

    /// <summary>Nøglen (KeyMasters kopi), når hændelsen handler om en nøgle (fornyet eller tilbagekaldt).</summary>
    public Guid? RelatedId { get; set; }

    public string DedupKey { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; }

    /// <summary>JSON med hændelsens nummer, titel, prioritet, status og endpoints. Indeholder aldrig hemmeligheder.</summary>
    public string Payload { get; set; } = string.Empty;

    /// <summary>Hvornår notifikationerne har behandlet hændelsen. Null: venter.</summary>
    public DateTime? ProcessedAt { get; set; }

    /// <summary>Hvad behandlingen gav, fx "2 mails lagt i kø" eller "Ingen modtagere".</summary>
    public string? ProcessedNote { get; set; }
}
