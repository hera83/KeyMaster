using System.ComponentModel.DataAnnotations;

namespace keymaster.Repositories.RemoteKeys.Dtos;

/// <summary>Nøglens status, som KeyMaster viser den. Beregnes ud fra kopien og de lokale oplysninger (RemoteKeyMapper.StatusOf).</summary>
public enum KeyStatus
{
    [Display(Name = "Aktiv", Description = "Nøglen virker på servicen.")]
    Active,

    [Display(Name = "Deaktiveret", Description = "Nøglen er slået fra på servicen og kan slås til igen.")]
    Inactive,

    [Display(Name = "Udløbet", Description = "Udløbsdatoen er passeret. Servicen afviser nøglen. Forny den for at bruge den igen.")]
    Expired,

    [Display(Name = "Ukendt udfald", Description = "En rotation fik ikke svar. Den gentages ikke automatisk. Synkronisér servicen for at afstemme.")]
    UnknownOutcome,

    [Display(Name = "Fjernet på servicen", Description = "Nøglen findes ikke længere på servicen. KeyMaster har bevaret historikken.")]
    Removed,

    [Display(Name = "Tilbagekaldt", Description = "Nøglen er slettet permanent på servicen fra KeyMaster. Historikken er bevaret.")]
    Revoked
}
