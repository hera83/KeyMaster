using System.Security.Cryptography;

namespace keymaster.Infrastructure.Secrets;

/// <summary>
/// Krypteringsnøglerne til secret store: den aktuelle nøgle fra SecretStore:EncryptionKey og tidligere nøgler fra
/// SecretStore:PreviousEncryptionKeys, som kun bruges til at dekryptere, indtil hemmelighederne er genkrypteret (rotation).
/// Hver nøgle har et id (de første 12 hex-tegn af nøglens SHA-256), som står i hver ciphertext, så den rigtige nøgle kan findes.
/// Nøglen ligger uden for databasen (miljøvariabel eller secret), så en kopi af databasen alene ikke afslører noget.
/// </summary>
public sealed class SecretKeyRing
{
    public const string EncryptionKeySetting = "SecretStore:EncryptionKey";
    public const string PreviousEncryptionKeysSetting = "SecretStore:PreviousEncryptionKeys";
    public const int KeySizeBytes = 32;
    private const int KeyIdLength = 12;

    private readonly Dictionary<string, byte[]> keys = new(StringComparer.Ordinal);

    public SecretKeyRing(byte[] currentKey, IEnumerable<byte[]>? previousKeys = null)
    {
        CurrentKeyId = Add(currentKey, EncryptionKeySetting);
        foreach (var key in previousKeys ?? [])
        {
            Add(key, PreviousEncryptionKeysSetting);
        }

        PreviousKeyIds = keys.Keys.Where(x => x != CurrentKeyId).Order(StringComparer.Ordinal).ToList();
    }

    /// <summary>Id'et på nøglen, som nye hemmeligheder krypteres med.</summary>
    public string CurrentKeyId { get; }

    /// <summary>Id'erne på alle nøgler, der kan dekryptere.</summary>
    public IReadOnlyCollection<string> KeyIds => keys.Keys;

    /// <summary>Id'erne på de tidligere nøgler (kun til dekryptering, indtil hemmelighederne er genkrypteret).</summary>
    public IReadOnlyList<string> PreviousKeyIds { get; }

    /// <summary>Om en hemmelighed krypteret med nøglen kan dekrypteres.</summary>
    public bool CanDecrypt(string keyId) => keys.ContainsKey(keyId);

    internal byte[] CurrentKey => keys[CurrentKeyId];

    internal bool TryGetKey(string keyId, out byte[] key) => keys.TryGetValue(keyId, out key!);

    public static string KeyIdOf(byte[] key) => Convert.ToHexStringLower(SHA256.HashData(key))[..KeyIdLength];

    /// <summary>
    /// Læser SecretStore:EncryptionKey og SecretStore:PreviousEncryptionKeys. Appen starter ikke, hvis en nøgle mangler eller er
    /// ugyldig. Beskederne nævner kun indstillingens navn og aldrig værdien.
    /// </summary>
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

        var key = Decode(value, EncryptionKeySetting);
        var previous = ReadPreviousKeys(configuration).Select(x => Decode(x, PreviousEncryptionKeysSetting)).ToList();
        return new SecretKeyRing(key, previous);
    }

    /// <summary>
    /// De tidligere nøgler: enten én tekst adskilt af komma, semikolon eller mellemrum (fx en miljøvariabel) eller en liste
    /// (SecretStore:PreviousEncryptionKeys:0, :1 …).
    /// </summary>
    private static IEnumerable<string> ReadPreviousKeys(IConfiguration configuration)
    {
        var section = configuration.GetSection(PreviousEncryptionKeysSetting);
        var values = section.GetChildren().Select(x => x.Value).Append(section.Value);
        return values
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .SelectMany(x => x!.Split([',', ';', ' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }

    private static byte[] Decode(string value, string setting)
    {
        try
        {
            return Convert.FromBase64String(value.Trim());
        }
        catch (FormatException)
        {
            throw new InvalidOperationException($"{setting} er ikke gyldig base64. En nøgle skal være {KeySizeBytes} tilfældige bytes i base64 (44 tegn).");
        }
    }

    private string Add(byte[] key, string setting)
    {
        if (key.Length != KeySizeBytes)
        {
            throw new InvalidOperationException(
                $"{setting} skal være præcis {KeySizeBytes} bytes (44 tegn i base64), men en nøgle er {key.Length} bytes.");
        }

        if (key.All(x => x == key[0]))
        {
            throw new InvalidOperationException($"{setting} er ikke tilfældig (alle bytes er ens). Generér en ny nøgle.");
        }

        var keyId = KeyIdOf(key);
        keys[keyId] = key.ToArray();
        return keyId;
    }
}
