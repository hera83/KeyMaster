using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using keymaster.Extensions;

namespace keymaster.Infrastructure.Authentication;

/// <summary>
/// TOTP efter RFC 6238 (HOTP efter RFC 4226): 6 cifre, 30 sekunder og HMAC-SHA1, som alle authenticator-apps understøtter.
/// En kode godtages i det aktuelle tidsvindue og ét vindue før og efter, så et ur, der går lidt forkert, ikke afviser brugeren.
/// </summary>
public static class Totp
{
    public const int Digits = 6;
    public const int PeriodSeconds = 30;

    /// <summary>Antal tidsvinduer før og efter det aktuelle, der godtages.</summary>
    public const int AllowedDrift = 1;

    public const string Issuer = "KeyMaster";

    /// <summary>En ny hemmelighed på 160 bit (anbefalet længde for HMAC-SHA1 i RFC 4226).</summary>
    public static byte[] GenerateSecret() => RandomNumberGenerator.GetBytes(20);

    public static long GetTimeStep(DateTimeOffset time) => time.ToUnixTimeSeconds() / PeriodSeconds;

    /// <summary>Koden for et tidsvindue. Antal cifre og algoritme kan vælges, så RFC 6238's testvektorer kan bruges.</summary>
    public static string ComputeCode(byte[] key, long timeStep, int digits = Digits, HashAlgorithmName? algorithm = null)
    {
        Span<byte> counter = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(counter, timeStep);

        var name = algorithm ?? HashAlgorithmName.SHA1;
        byte[] hash;
        if (name == HashAlgorithmName.SHA1) hash = HMACSHA1.HashData(key, counter);
        else if (name == HashAlgorithmName.SHA256) hash = HMACSHA256.HashData(key, counter);
        else if (name == HashAlgorithmName.SHA512) hash = HMACSHA512.HashData(key, counter);
        else throw new ArgumentOutOfRangeException(nameof(algorithm), name.Name, "TOTP understøtter SHA1, SHA256 og SHA512.");

        // Dynamisk afkortning (RFC 4226, afsnit 5.3).
        var offset = hash[^1] & 0x0F;
        var binary = ((hash[offset] & 0x7F) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
        var modulo = (int)Math.Pow(10, digits);
        return (binary % modulo).ToString("D" + digits, CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Finder det tidsvindue, koden passer til (det aktuelle ± <see cref="AllowedDrift"/>), eller null.
    /// Alle vinduer sammenlignes i konstant tid. Det er kalderens opgave at afvise et vindue, der allerede er brugt.
    /// </summary>
    public static long? FindTimeStep(byte[] key, string code, DateTimeOffset now)
    {
        var normalized = Normalize(code);
        if (normalized.Length != Digits || !normalized.All(char.IsAsciiDigit))
        {
            return null;
        }

        var provided = Encoding.ASCII.GetBytes(normalized);
        var current = GetTimeStep(now);
        long? match = null;
        for (var drift = -AllowedDrift; drift <= AllowedDrift; drift++)
        {
            var step = current + drift;
            if (CryptographicOperations.FixedTimeEquals(provided, Encoding.ASCII.GetBytes(ComputeCode(key, step))))
            {
                match ??= step;
            }
        }

        return match;
    }

    /// <summary>Fjerner mellemrum og bindestreger, som brugere ofte skriver koden med.</summary>
    public static string Normalize(string? code) =>
        new((code ?? string.Empty).Where(x => x is not (' ' or '-' or ' ')).ToArray());

    /// <summary>Adressen, authenticator-appen læser fra QR-koden (Key Uri Format).</summary>
    public static string CreateUri(string accountName, byte[] key)
    {
        var label = Uri.EscapeDataString(Issuer) + ":" + Uri.EscapeDataString(accountName);
        return $"otpauth://totp/{label}?secret={Base32Helper.Encode(key)}&issuer={Uri.EscapeDataString(Issuer)}" +
               $"&algorithm=SHA1&digits={Digits}&period={PeriodSeconds}";
    }
}
