namespace keymaster.Managers.Mail.Dtos;

public class EnqueueMailResultDto
{
    /// <summary>Antal mails lagt i kø.</summary>
    public int Enqueued { get; set; }

    /// <summary>Antal modtagere, der allerede havde mailen (samme DedupKey).</summary>
    public int Duplicates { get; set; }

    /// <summary>Modtagere, der ikke er gyldige e-mailadresser, og som derfor er sprunget over.</summary>
    public List<string> Invalid { get; set; } = [];
}
