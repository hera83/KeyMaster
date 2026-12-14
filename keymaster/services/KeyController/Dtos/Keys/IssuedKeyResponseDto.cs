namespace keymaster.Services.KeyController.Dtos.Keys;

/// <summary>Svaret fra Create og Rollover: nøglen og den rå værdi, som servicen kun viser denne ene gang.</summary>
public class IssuedKeyResponseDto : KeyDto
{
    /// <summary>Den rå nøgle. Kan ikke logges eller skrives som JSON (se KeySecret).</summary>
    public KeySecret? Key { get; set; }
}
