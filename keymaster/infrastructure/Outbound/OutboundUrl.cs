namespace keymaster.Infrastructure.Outbound;

/// <summary>
/// Kontrol af adresser til udgående kald, før de gemmes eller bruges: kun absolutte http- og https-adresser med en vært
/// og aldrig brugernavn eller adgangskode i adressen. Om http og værten er tilladt, afgør OutboundPolicy.
/// </summary>
public static class OutboundUrl
{
    public static string? Validate(string? value, out Uri? uri)
    {
        uri = null;
        if (string.IsNullOrWhiteSpace(value) || !Uri.TryCreate(value.Trim(), UriKind.Absolute, out var parsed))
        {
            return "Skriv en fuld adresse, der starter med https:// eller http://.";
        }

        var error = Validate(parsed);
        if (error is null)
        {
            uri = parsed;
        }

        return error;
    }

    public static string? Validate(Uri uri)
    {
        if (!uri.IsAbsoluteUri)
        {
            return "Skriv en fuld adresse, der starter med https:// eller http://.";
        }

        if (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
        {
            return "Kun adresser med https:// eller http:// er tilladt.";
        }

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            return "Adressen må ikke indeholde brugernavn eller adgangskode. Nøgler og adgangskoder gemmes i KeyMasters hemmeligheder.";
        }

        if (string.IsNullOrWhiteSpace(uri.Host))
        {
            return "Adressen mangler en vært.";
        }

        return null;
    }

    /// <summary>Skema, vært og port, fx https://api.example.com:443. Bruges i beskeder og logs.</summary>
    public static string Origin(Uri uri) => $"{uri.Scheme}://{uri.Host}:{uri.Port}";

    /// <summary>Skema, vært, port og sti uden query og fragment. Bruges i beskeder og logs.</summary>
    public static string Describe(Uri uri) => Origin(uri) + uri.AbsolutePath;
}
