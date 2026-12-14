using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>Tilstanden af en mail i mailkøen. Gemmes som tekst, så navnene må ikke ændres.</summary>
public enum NotificationJobState
{
    [Display(Name = "Planlagt", Description = "Venter på at blive sendt.")]
    Scheduled,

    [Display(Name = "Sender", Description = "Bliver sendt lige nu.")]
    Sending,

    [Display(Name = "Genforsøg", Description = "Fejlede midlertidigt og sendes igen senere.")]
    Retrying,

    [Display(Name = "Sendt", Description = "SMTP-serveren har taget imod mailen.")]
    Sent,

    [Display(Name = "Fejlet", Description = "Testmailen kunne ikke sendes. Testmails gentages ikke.")]
    Failed,

    [Display(Name = "Opgivet", Description = "Dead-letter: fejlede permanent eller for mange gange. Sendes kun igen ved et manuelt genforsøg.")]
    DeadLetter,

    [Display(Name = "Annulleret", Description = "Blev ikke sendt, fordi den blev annulleret.")]
    Cancelled
}
