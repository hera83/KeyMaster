namespace keymaster.Repositories.Secrets.Dtos;

public class CreateSecretDto
{
    /// <summary>Hvad hemmeligheden bruges til, fx "service.master-key". Små bogstaver, tal, punktum og bindestreg.</summary>
    public string Purpose { get; set; } = string.Empty;

    /// <summary>Klarteksten. Krypteres i repositoriet og gemmes aldrig som klartekst.</summary>
    public string Value { get; set; } = string.Empty;
}
