using System.Security.Cryptography;
using System.Text;

namespace keymaster.Infrastructure.Authentication;

/// <summary>
/// Gendannelseskoder til totrinsbekræftelse: 10 koder på 12 tegn (ca. 59 bit) i formatet xxxx-xxxx-xxxx.
/// Tegnene er valgt, så de ikke kan forveksles (ingen i, l, o, 0 og 1). Kun et hash gemmes, og hver kode kan bruges én gang.
/// </summary>
public static class RecoveryCodes
{
    public const int Count = 10;
    private const int Length = 12;
    private const string Alphabet = "abcdefghjkmnpqrstuvwxyz23456789";

    public static List<string> Generate()
    {
        List<string> codes = [];
        while (codes.Count < Count)
        {
            var raw = RandomNumberGenerator.GetString(Alphabet, Length);
            var code = $"{raw[..4]}-{raw[4..8]}-{raw[8..]}";
            if (!codes.Contains(code))
            {
                codes.Add(code);
            }
        }

        return codes;
    }

    /// <summary>Små bogstaver uden mellemrum og bindestreger, så koden kan skrives på flere måder.</summary>
    public static string Normalize(string? code) =>
        new((code ?? string.Empty).Where(x => x is not (' ' or '-' or ' ')).Select(char.ToLowerInvariant).ToArray());

    /// <summary>
    /// SHA-256 af koden bundet til brugeren. Et hurtigt hash er nok, fordi koden er lang og tilfældig.
    /// </summary>
    public static string Hash(Guid userId, string code) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"keymaster:recovery:{userId:N}:{Normalize(code)}")));

    /// <summary>Ligner input en gendannelseskode (og ikke en TOTP-kode)?</summary>
    public static bool LooksLikeRecoveryCode(string? code) => Normalize(code).Length == Length;
}
