using System.Text;

namespace keymaster.Extensions;

/// <summary>
/// CSV til regneark (RFC 4180 med semikolon, som dansk Excel bruger): alle felter i anførselstegn, anførselstegn fordobles,
/// og felter, der begynder med et tegn, et regneark kan læse som en formel, får en apostrof foran, så de altid er tekst (A35).
/// </summary>
public static class CsvHelper
{
    public const char Separator = ';';
    public const string NewLine = "\r\n";

    // =, +, -, @, tabulator og linjeskift (OWASP CSV injection) og de brede varianter, som nogle regneark også godtager.
    private static readonly char[] FormulaStarts = ['=', '+', '-', '@', '\t', '\r', '\n', '\uFF1D', '\uFF0B', '\uFF0D', '\uFF20'];

    /// <summary>Ét felt i anførselstegn. Tomt og null bliver til "".</summary>
    public static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return "\"\"";
        }

        var text = IsFormula(value) ? "'" + value : value;
        return "\"" + text.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
    }

    /// <summary>Sand, når teksten (også efter mellemrum i starten) begynder med et tegn, der kan starte en formel.</summary>
    public static bool IsFormula(string value)
    {
        if (value.Length == 0)
        {
            return false;
        }

        if (Array.IndexOf(FormulaStarts, value[0]) >= 0)
        {
            return true;
        }

        var trimmed = value.TrimStart(' ', '\u00A0');
        return trimmed.Length > 0 && trimmed.Length < value.Length && Array.IndexOf(FormulaStarts, trimmed[0]) >= 0;
    }

    /// <summary>Tilføjer én række afsluttet med CRLF.</summary>
    public static void AppendRow(StringBuilder builder, IEnumerable<string?> fields)
    {
        builder.AppendJoin(Separator, fields.Select(Escape));
        builder.Append(NewLine);
    }

    /// <summary>Teksten som UTF-8 med BOM, så regneark læser æ, ø og å rigtigt.</summary>
    public static byte[] ToUtf8WithBom(string csv)
    {
        var preamble = Encoding.UTF8.GetPreamble();
        var bytes = new byte[preamble.Length + Encoding.UTF8.GetByteCount(csv)];
        preamble.CopyTo(bytes, 0);
        Encoding.UTF8.GetBytes(csv, 0, csv.Length, bytes, preamble.Length);
        return bytes;
    }
}
