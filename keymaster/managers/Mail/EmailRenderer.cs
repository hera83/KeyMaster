using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using keymaster.Data.Configurations;
using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Managers.Mail.Dtos;

namespace keymaster.Managers.Mail;

/// <summary>
/// Renderer skabeloner. Skabelonen er ren tekst med {{variabler}}. Værdierne er altid tekst: i emnet fjernes linjeskift og
/// kontroltegn (ingen header injection), og i HTML-udgaven HTML-encodes både skabelonen og værdierne, før afsnit, linjeskift
/// og links (kun http og https) laves. Administratoren kan derfor aldrig skrive HTML eller scripts i en mail.
/// </summary>
public static partial class EmailRenderer
{
    /// <summary>Værdien for en variabel, der ikke har nogen værdi.</summary>
    public const string Missing = "–";

    [GeneratedRegex(@"\{\{\s*([^{}\s]*)\s*\}\}")]
    private static partial Regex Placeholder();

    [GeneratedRegex(@"https?://[^\s<>""']+", RegexOptions.IgnoreCase)]
    private static partial Regex Url();

    /// <summary>De variabler, teksten bruger, i den rækkefølge de står.</summary>
    public static List<string> UsedVariables(string text) =>
        Placeholder().Matches(text).Select(x => x.Groups[1].Value).Distinct(StringComparer.Ordinal).ToList();

    /// <summary>Fejl i emne og indhold: tomme felter, for lange felter, ukendte variabler og {{ uden }}. Tom liste: gyldig.</summary>
    public static List<(string Field, string Message)> Validate(EmailTemplateType type, string? subject, string? body)
    {
        List<(string, string)> errors = [];
        var allowed = EmailTemplateCatalog.For(type).Select(x => x.Name).ToHashSet(StringComparer.Ordinal);
        foreach (var (field, text, max) in new[] { ("Subject", subject, EmailTemplateConfiguration.SubjectLength), ("Body", body, EmailTemplateConfiguration.BodyLength) })
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                errors.Add((field, field == "Subject" ? "Skriv et emne." : "Skriv indholdet."));
                continue;
            }

            if (text.Length > max)
            {
                errors.Add((field, $"Højst {max} tegn."));
            }

            if (field == "Subject" && text.Any(c => c is '\r' or '\n'))
            {
                errors.Add((field, "Emnet skal stå på én linje."));
            }

            var unknown = UsedVariables(text).Where(x => !allowed.Contains(x)).ToList();
            if (unknown.Count > 0)
            {
                errors.Add((field, $"Ukendte variabler: {string.Join(", ", unknown.Select(x => "{{" + x + "}}"))}. Tilladt: {string.Join(", ", allowed.Select(x => "{{" + x + "}}"))}."));
            }

            var rest = Placeholder().Replace(text, string.Empty);
            if (rest.Contains("{{", StringComparison.Ordinal) || rest.Contains("}}", StringComparison.Ordinal))
            {
                errors.Add((field, "En variabel skrives som {{navn}}. Der er {{ eller }} uden sin modpart."));
            }
        }

        return errors;
    }

    /// <summary>Renderer skabelonen med værdierne. Variabler uden værdi bliver til "–".</summary>
    public static RenderedEmailDto Render(string subject, string body, IReadOnlyDictionary<string, string?> values)
    {
        string Value(Match match) =>
            values.TryGetValue(match.Groups[1].Value, out var value) && !string.IsNullOrWhiteSpace(value) ? value : Missing;

        var renderedSubject = MailHeaderHelper.Clean(Placeholder().Replace(subject, match => MailHeaderHelper.Clean(Value(match))));
        var text = Placeholder().Replace(body.ReplaceLineEndings("\n"), match => Value(match).ReplaceLineEndings("\n"));

        return new RenderedEmailDto
        {
            Subject = renderedSubject.Truncate(NotificationJobConfiguration.SubjectLength),
            TextBody = text,
            HtmlBody = ToHtml(renderedSubject, text)
        };
    }

    /// <summary>HTML ud fra teksten: alt encodes, tomme linjer giver afsnit, linjeskift giver br, og http(s)-adresser bliver til links.</summary>
    public static string ToHtml(string subject, string text)
    {
        var builder = new StringBuilder();
        builder.Append("<!DOCTYPE html>\n<html lang=\"da\">\n<head>\n<meta charset=\"utf-8\">\n<title>")
            .Append(WebUtility.HtmlEncode(subject))
            .Append("</title>\n</head>\n<body>\n");

        var paragraphs = text.Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var paragraph in paragraphs)
        {
            var encoded = WebUtility.HtmlEncode(paragraph);
            var linked = Url().Replace(encoded, match => $"<a href=\"{match.Value}\">{match.Value}</a>");
            builder.Append("<p>").Append(linked.Replace("\n", "<br>\n", StringComparison.Ordinal)).Append("</p>\n");
        }

        return builder.Append("</body>\n</html>\n").ToString();
    }
}
