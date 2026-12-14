namespace keymaster.Managers.Notifications.Dtos;

/// <summary>Resultatet af ét gennemløb af outboxen.</summary>
public class OutboxDispatchResultDto
{
    /// <summary>Hændelser, der er behandlet og markeret.</summary>
    public int Processed { get; set; }

    /// <summary>Mails lagt i kø.</summary>
    public int Enqueued { get; set; }

    /// <summary>Hændelser, der fejlede og prøves igen næste gang.</summary>
    public int Failed { get; set; }
}
