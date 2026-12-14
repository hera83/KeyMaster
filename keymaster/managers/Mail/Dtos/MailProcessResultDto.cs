namespace keymaster.Managers.Mail.Dtos;

/// <summary>Resultatet af ét gennemløb af mailkøen.</summary>
public class MailProcessResultDto
{
    /// <summary>SMTP er ikke sat op, så køen står stille, og intet er claimet.</summary>
    public bool NotConfigured { get; set; }

    public int Claimed { get; set; }
    public int Sent { get; set; }
    public int Retrying { get; set; }
    public int DeadLetter { get; set; }

    /// <summary>Mails, der ikke længere var claimet af instansen lige før afsendelsen (annulleret eller taget af en anden).</summary>
    public int Skipped { get; set; }

    /// <summary>Påmindelser om udløb, der blev annulleret, fordi nøglen er ændret eller ikke længere kan få påmindelser.</summary>
    public int Superseded { get; set; }
}
