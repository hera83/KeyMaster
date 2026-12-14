using System.Text.RegularExpressions;

namespace keymaster.Extensions;

/// <summary>
/// Fjerner secrets fra tekst, før den logges, gemmes eller vises: API-nøgler, headerne x-api-key og Authorization,
/// Bearer-tokens, JWT'er, adgangskoder og tokens i nøgle=værdi-par (også JSON og query-strenge) og brugerinfo i URL'er.
/// Værdien erstattes af <see cref="Marker"/>. Navnet på feltet bevares, så teksten stadig kan forstås.
/// </summary>
public static partial class SecretRedactor
{
    public const string Marker = "[REDIGERET]";

    // Navne på felter, hvis værdi altid er hemmelig. Matcher også fx client_secret, X-Api-Key og masterKey.
    private const string SecretNames =
        @"x-api-key|api[-_]?key|apikey|master[-_]?key|password|passwd|pwd|adgangskode|kodeord|" +
        @"secret|access[-_]?token|refresh[-_]?token|id[-_]?token|token|session[-_]?id|private[-_]?key|signature";

    // Headere, hvor hele værdien til linjens slutning er hemmelig.
    private const string SecretHeaders = @"authorization|proxy-authorization|cookie|set-cookie";

    public static string Redact(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text ?? string.Empty;
        }

        var result = UrlUserInfo().Replace(text, "${scheme}" + Marker + "@");
        result = JsonPair().Replace(result, "${key}\"" + Marker + "\"");
        result = HeaderOrPair().Replace(result, "${key}" + Marker);
        result = Bearer().Replace(result, "${scheme}" + Marker);
        result = Jwt().Replace(result, Marker);
        result = PrefixedKey().Replace(result, "${prefix}" + Marker);
        return result;
    }

    /// <summary>"password": "…" og "x-api-key":"…" i JSON.</summary>
    [GeneratedRegex("(?<key>\"(?:[A-Za-z0-9_-]*[-_])?(?:" + SecretNames + "|" + SecretHeaders + ")\"\\s*:\\s*)\"(?:[^\"\\\\]|\\\\.)*\"", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex JsonPair();

    /// <summary>
    /// x-api-key: …, Authorization: Bearer …, password=… og ?token=… i headere, query-strenge og fri tekst.
    /// Værdien går til linjeskift, &amp;, komma, semikolon, anførselstegn eller mellemrum (for Authorization til linjens slutning).
    /// </summary>
    // Atomiske grupper om mellemrum og anførselstegn, så lookahead'en ikke kan omgås ved backtracking (idempotens).
    [GeneratedRegex(
        "(?<key>(?<![A-Za-z0-9-])(?:" + SecretHeaders + ")(?>\\s*):(?>\\s*))(?!\\[REDIGERET\\])[^\\r\\n\"']+" +
        "|(?<key>(?<![A-Za-z0-9])(?:" + SecretNames + ")(?>\\s*)[:=](?>\\s*)(?>[\"']?))(?!\\[REDIGERET\\])[^\\s&,;\"'<>]+",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HeaderOrPair();

    /// <summary>Bearer- og Basic-tokens uden for en header.</summary>
    [GeneratedRegex(@"(?<scheme>\b(?:bearer|basic)\s+)(?!\[REDIGERET\])[A-Za-z0-9\-._~+/]{8,}=*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Bearer();

    /// <summary>JSON Web Tokens (header.payload.signatur).</summary>
    [GeneratedRegex(@"\beyJ[A-Za-z0-9_-]{5,}\.[A-Za-z0-9_-]{5,}\.[A-Za-z0-9_-]*", RegexOptions.CultureInvariant)]
    private static partial Regex Jwt();

    /// <summary>Nøgler med præfiks, fx ak_ + 64 hex (KeyController-standarden), sk_, pk_ og mk_. Mindst 16 tegn efter præfikset.</summary>
    [GeneratedRegex(@"(?<prefix>\b(?:ak|mk|sk|pk|rk|key)_)[A-Za-z0-9]{16,}\b", RegexOptions.CultureInvariant)]
    private static partial Regex PrefixedKey();

    /// <summary>https://bruger:adgangskode@vært.</summary>
    [GeneratedRegex(@"(?<scheme>\b[a-z][a-z0-9+.-]*://)[^/\s:@]+:[^/\s@]+@", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex UrlUserInfo();
}
