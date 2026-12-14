namespace keymaster.Data.Models;

/// <summary>
/// En krypteret hemmelighed (fx en Master Key eller SMTP-adgangskoden). Klarteksten gemmes aldrig.
/// Ciphertext er AES-256-GCM fra SecretProtector og er bundet til rækkens Id og Purpose.
/// </summary>
public class Secret : EntityBase
{
    /// <summary>Hvad hemmeligheden bruges til, fx "service.master-key". Små bogstaver, tal, punktum og bindestreg.</summary>
    public string Purpose { get; set; } = string.Empty;

    /// <summary>Id'et på krypteringsnøglen, der krypterede værdien (de første 12 hex-tegn af nøglens SHA-256).</summary>
    public string KeyId { get; set; } = string.Empty;

    public string Ciphertext { get; set; } = string.Empty;
}
