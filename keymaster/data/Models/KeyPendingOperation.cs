using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>
/// En handling på servicen med ukendt udfald (timeout eller afbrudt svar). Gentages aldrig automatisk.
/// Den næste vellykkede synkronisering afstemmer den. Gemmes som tekst.
/// </summary>
public enum KeyPendingOperation
{
    [Display(Name = "Oprettelse")]
    Create,

    [Display(Name = "Rotation")]
    Rollover
}
