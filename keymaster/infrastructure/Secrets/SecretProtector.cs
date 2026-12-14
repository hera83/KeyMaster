using System.Security.Cryptography;
using System.Text;

namespace keymaster.Infrastructure.Secrets;

/// <summary>
/// Krypterer hemmeligheder med AES-256-GCM. Hver værdi får en ny tilfældig nonce, og formatet er
/// <c>v1:&lt;nøgle-id&gt;:&lt;base64(nonce | tag | ciphertext)&gt;</c>. Associated data binder ciphertexten til dens række,
/// så en ciphertext ikke kan flyttes til en anden række eller et andet formål.
/// Bruges kun af repositories/Secrets. Klarteksten logges, gemmes og vises aldrig.
/// </summary>
public class SecretProtector(SecretKeyRing keyRing)
{
    public const int MaxPlaintextBytes = 8192;
    private const string Version = "v1";
    private const int NonceSize = 12;
    private const int TagSize = 16;

    public string CurrentKeyId => keyRing.CurrentKeyId;

    public ProtectedSecret Protect(string plaintext, string associatedData)
    {
        ArgumentNullException.ThrowIfNull(plaintext);
        var plainBytes = Encoding.UTF8.GetBytes(plaintext);
        if (plainBytes.Length > MaxPlaintextBytes)
        {
            throw new ArgumentException($"Hemmeligheden er for lang (højst {MaxPlaintextBytes} bytes).", nameof(plaintext));
        }

        var payload = new byte[NonceSize + TagSize + plainBytes.Length];
        var nonce = payload.AsSpan(0, NonceSize);
        var tag = payload.AsSpan(NonceSize, TagSize);
        var cipher = payload.AsSpan(NonceSize + TagSize);
        RandomNumberGenerator.Fill(nonce);

        using (var aes = new AesGcm(keyRing.CurrentKey, TagSize))
        {
            aes.Encrypt(nonce, plainBytes, cipher, tag, Encoding.UTF8.GetBytes(associatedData));
        }

        CryptographicOperations.ZeroMemory(plainBytes);
        return new ProtectedSecret(keyRing.CurrentKeyId, $"{Version}:{keyRing.CurrentKeyId}:{Convert.ToBase64String(payload)}");
    }

    public string Unprotect(string ciphertext, string associatedData)
    {
        var parts = ciphertext.Split(':', 3);
        if (parts.Length != 3 || parts[0] != Version)
        {
            throw new SecretStoreException("Hemmeligheden har et ukendt format og kan ikke dekrypteres.");
        }

        if (!keyRing.TryGetKey(parts[1], out var key))
        {
            throw new SecretStoreException(
                $"Hemmeligheden er krypteret med nøglen {parts[1]}, som ikke er indlæst (aktuel nøgle: {keyRing.CurrentKeyId}). " +
                $"Er {SecretKeyRing.EncryptionKeySetting} ændret?");
        }

        byte[] payload;
        try
        {
            payload = Convert.FromBase64String(parts[2]);
        }
        catch (FormatException)
        {
            throw new SecretStoreException("Hemmeligheden er ødelagt (ugyldig base64) og kan ikke dekrypteres.");
        }

        if (payload.Length < NonceSize + TagSize)
        {
            throw new SecretStoreException("Hemmeligheden er ødelagt (for kort) og kan ikke dekrypteres.");
        }

        var plainBytes = new byte[payload.Length - NonceSize - TagSize];
        try
        {
            using var aes = new AesGcm(key, TagSize);
            aes.Decrypt(payload.AsSpan(0, NonceSize), payload.AsSpan(NonceSize + TagSize), payload.AsSpan(NonceSize, TagSize),
                plainBytes, Encoding.UTF8.GetBytes(associatedData));
            return Encoding.UTF8.GetString(plainBytes);
        }
        catch (AuthenticationTagMismatchException)
        {
            throw new SecretStoreException(
                $"Hemmeligheden kunne ikke dekrypteres med nøglen {parts[1]}: den er ændret, flyttet til en anden række eller krypteret med en anden nøgle.");
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plainBytes);
        }
    }
}
