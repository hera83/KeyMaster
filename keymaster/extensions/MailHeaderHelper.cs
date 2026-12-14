using System.Text;

namespace keymaster.Extensions;

/// <summary>Tekst, der skal stå i en mail-header (emne og navne): linjeskift og kontroltegn bliver til ét mellemrum, så teksten ikke kan tilføje headere (header injection).</summary>
public static class MailHeaderHelper
{
    public static string Clean(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(value.Length);
        var lastWasSpace = false;
        foreach (var character in value)
        {
            var isSpace = char.IsControl(character) || char.IsWhiteSpace(character) || character == (char)0x2028 || character == (char)0x2029;
            if (isSpace)
            {
                if (!lastWasSpace)
                {
                    builder.Append(' ');
                }

                lastWasSpace = true;
            }
            else
            {
                builder.Append(character);
                lastWasSpace = false;
            }
        }

        return builder.ToString().Trim();
    }
}
