using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>Om nøglen findes på servicen ifølge seneste komplette synkronisering. Gemmes som tekst.</summary>
public enum RemoteKeyState
{
    [Display(Name = "Findes")]
    Present,

    [Display(Name = "Fjernet", Description = "Manglede i et komplet svar fra KeyController. Rækken og den lokale historik er bevaret.")]
    Removed
}
