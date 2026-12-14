using System.Security.Cryptography;

namespace keymaster.Infrastructure.Secrets;

/// <summary>
/// Krypteringsnøglerne til secret store: den aktuelle nøgle fra SecretStore:EncryptionKey og (efter rotation i step 17) tidligere nøgler.
/// Hver nøgle har et id (de første 12 hex-tegn af nøglens SHA-256), som står i hver ciphertext, så den rigtige nøgle kan findes.
/// Nøglen ligger uden for databasen (miljøvariabel eller secret), så en kopi af databasen alene ikke afslører noget.
/// </summary>
public sealed class SecretKeyRing
{
    public const string EncryptionKeySetting = "SecretStore:EncryptionKey";
    public const int KeySizeBytes = 32;
    private const int KeyIdLength = 12;

    private readonly Dictionary<string, byte[]> keys = new(StringComparer.Ordinal);

    public SecretKeyRing(byte[] currentKey, IEnumerable<byte[]>? previousKeys = null)
    {
        CurrentKeyId = Add(currentKey);
        foreach (var key in previousKeys ?? [])
        {
            Add(key);
        }
    }

    /// <summary>Id'et på nøglen, som nye hemmeligheder krypteres med.</summary>
    public string CurrentKeyId { get; }

    /// <summary>Id'erne på alle nøgler, der kan dekryptere.</summary>
    public IReadOnlyCollection<string> KeyIds => keys.Keys;

    internal byte[] CurrentKey => keys[CurrentKeyId];

    internal bool TryGetKey(string keyId, out byte[] key) => keys.TryGetValue(keyId, out key!);

    public static string KeyIdOf(byte[] key) => Convert.ToHexStringLower(SHA256.HashData(key))[..KeyIdLength];

    /// <summary>Læser SecretStore:EncryptionKey. Appen starter ikke, hvis nøglen mangler eller er ugyldig.</summary>
    public static SecretKeyRing FromConfiguration(IConfiguration configuration)
    {
        var value = configuration[EncryptionKeySetting];
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException(
                $"{EncryptionKeySetting} mangler. KeyMaster krypterer Master Keys og andre hemmeligheder med den og kan ikke starte uden. " +
                $"Sæt den til {KeySizeBytes} tilfældige bytes i base64, fx som miljøvariablen SecretStore__EncryptionKey. " +
                "Gem nøglen sikkert og adskilt fra databasen: uden den kan hemmelighederne ikke læses. Se manualen, afsnit 7.");
        }

        byte[] key;
        try
        {
            key = Convert.FromBase64String(value.Trim());
        }
        catch (FormatException)
        {
            throw new InvalidOperationException($"{EncryptionKeySetting} er ikke gyldig base64. Den skal være {KeySizeBytes} tilfældige bytes i base64 (44 tegn).");
        }

        return new SecretKeyRing(key);
    }

    private string Add(byte[] key)
    {
        if (key.Length != KeySizeBytes)
        {
            throw new InvalidOperationException(
                $"{EncryptionKeySetting} skal være præcis {KeySizeBytes} bytes (44 tegn i base64), men er {key.Length} bytes.");
        }

        if (key.All(x => x == key[0]))
        {
            throw new InvalidOperationException($"{EncryptionKeySetting} er ikke tilfældig (alle bytes er ens). Generér en ny nøgle.");
        }

        var keyId = KeyIdOf(key);
        keys[keyId] = key.ToArray();
        return keyId;
    }
}
