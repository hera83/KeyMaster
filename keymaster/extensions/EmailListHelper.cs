using System.Net.Mail;

namespace keymaster.Extensions;

/// <summary>Lister af e-mailadresser adskilt af komma, semikolon eller linjeskift.</summary>
public static class EmailListHelper
{
    private static readonly char[] Separators = [',', ';', '\n', '\r'];

    /// <summary>Adresserne i teksten uden dubletter (store og små bogstaver er ens), og de dele, der ikke er gyldige adresser.</summary>
    public static (List<string> Valid, List<string> Invalid) Parse(string? text)
    {
        List<string> valid = [];
        List<string> invalid = [];
        foreach (var part in (text ?? string.Empty).Split(Separators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (MailAddress.TryCreate(part, out var address) && address.Address == part && part.Contains('.', StringComparison.Ordinal))
            {
                if (!valid.Contains(part, StringComparer.OrdinalIgnoreCase))
                {
                    valid.Add(part);
                }
            }
            else
            {
                invalid.Add(part);
            }
        }

        return (valid, invalid);
    }

    /// <summary>Adresserne skrevet ens: adskilt af "; ". null, når der ingen er.</summary>
    public static string? Normalize(IReadOnlyCollection<string> addresses) => addresses.Count == 0 ? null : string.Join("; ", addresses);
}
