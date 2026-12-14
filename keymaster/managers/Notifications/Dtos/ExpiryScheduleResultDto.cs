namespace keymaster.Managers.Notifications.Dtos;

/// <summary>Resultatet af én planlægning af påmindelser om udløb.</summary>
public class ExpiryScheduleResultDto
{
    /// <summary>Nøgler, der kan få påmindelser, og som er vurderet.</summary>
    public int Keys { get; set; }

    /// <summary>Mails lagt i kø (én pr. nøgle, trin og modtager).</summary>
    public int Enqueued { get; set; }

    /// <summary>Mails, der allerede lå i køen (samme nøgle, revision, trin og modtager).</summary>
    public int Duplicates { get; set; }

    /// <summary>Påmindelser, der blev annulleret, fordi nøglen er ændret eller ikke længere kan få påmindelser.</summary>
    public int Superseded { get; set; }

    /// <summary>Nøgler, hvor ingen modtager kunne findes.</summary>
    public int WithoutRecipients { get; set; }
}
