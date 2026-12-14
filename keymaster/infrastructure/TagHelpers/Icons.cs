namespace keymaster.Infrastructure.TagHelpers;

/// <summary>SVG-stierne til ikonerne (24x24, streg). De første kommer fra prototypen i .poc/poc/app.js.</summary>
public static class Icons
{
    public const string Fallback = "server";

    private static readonly Dictionary<string, string> Paths = new(StringComparer.Ordinal)
    {
        // Fra prototypen
        ["key"] = "M21 2l-2 2m-6 7a5 5 0 1 1 7-7 5 5 0 0 1-7 7zM14 10L3 21v-4l4-4h3v-3",
        ["home"] = "M3 10l9-7 9 7v11h-7v-7h-4v7H3z",
        ["server"] = "M4 3h16v7H4zM4 14h16v7H4zM7 6h1m-1 11h1",
        ["users"] = "M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2m17-12a4 4 0 0 1 0 8m-9-5a4 4 0 1 0 0-8 4 4 0 0 0 0 8z",
        ["shield"] = "M12 22S3 18 3 10V5l9-3 9 3v5c0 8-9 12-9 12zM8 12l3 3 5-6",
        ["activity"] = "M2 12h5l3-8 4 16 3-8h5",
        ["alert"] = "M12 3L2 21h20L12 3zm0 6v5m0 3v1",
        ["bell"] = "M18 8a6 6 0 0 0-12 0c0 7-3 8-3 8h18s-3-1-3-8m-8 12a2 2 0 0 0 4 0",
        ["mail"] = "M3 5h18v14H3zM3 6l9 7 9-7",
        ["history"] = "M3 12a9 9 0 1 0 3-7M3 4v6h6m3-3v6l4 2",
        ["book"] = "M12 5c-3-3-7-3-10-2v16c4-1 7-1 10 2 3-3 6-3 10-2V3c-3-1-7-1-10 2zm0 0v16",
        ["settings"] = "M12 8a4 4 0 1 0 0 8 4 4 0 0 0 0-8zM10 2h4l1 3 3 1 3-1 2 4-2 2v3l2 2-2 4-3-1-3 1-1 3h-4l-1-3-3-1-3 1-2-4 2-2v-3L1 9l2-4 3 1 3-1z",
        ["search"] = "M10 3a7 7 0 1 0 0 14 7 7 0 0 0 0-14zm5 12 6 6",
        ["sun"] = "M12 7a5 5 0 1 0 0 10 5 5 0 0 0 0-10zm0-5v2m0 16v2M2 12h2m16 0h2M5 5l2 2m10 10 2 2M5 19l2-2M17 7l2-2",
        ["plus"] = "M12 5v14M5 12h14",
        ["refresh"] = "M20 7v5h-5M4 17v-5h5m-4-3a8 8 0 0 1 14-3m0 9a8 8 0 0 1-14 3",
        ["check"] = "M4 12l5 5L20 6",
        ["x"] = "M5 5l14 14M19 5L5 19",
        ["arrow"] = "M5 12h14m-5-5 5 5-5 5",
        ["clock"] = "M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18zm0 4v5l4 2",
        ["lock"] = "M5 11h14v10H5zm3 0V7a4 4 0 0 1 8 0v4",
        ["code"] = "M8 6l-6 6 6 6m8-12 6 6-6 6m-2-15-4 18",
        ["filter"] = "M3 5h18l-7 8v6l-4 2v-8z",
        ["dots"] = "M5 12h1m5 0h1m5 0h1",
        ["logout"] = "M9 3H3v18h6m4-15 6 6-6 6m-5-6h11",

        // KeyMasters egne
        ["menu"] = "M4 6h16M4 12h16M4 18h16",
        ["chevron"] = "M6 9l6 6 6-6",
        ["arrow-left"] = "M19 12H5m5 5-5-5 5-5",
        ["copy"] = "M9 9h11v11H9zM5 15H4V4h11v1",
        ["moon"] = "M21 13a9 9 0 1 1-10-10 7 7 0 0 0 10 10z",
        ["monitor"] = "M3 4h18v12H3zM8 20h8m-4-4v4",
        ["user"] = "M20 21a8 8 0 0 0-16 0m8-10a4 4 0 1 0 0-8 4 4 0 0 0 0 8z",
        ["info"] = "M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18zm0 8v5m0-8v1",
        ["trash"] = "M4 7h16M10 11v6m4-6v6M6 7l1 13h10l1-13M9 7V4h6v3",
        ["edit"] = "M4 20h4L19 9l-4-4L4 16v4zm10-14 4 4",
        ["eye"] = "M2 12s4-7 10-7 10 7 10 7-4 7-10 7S2 12 2 12zm10-3a3 3 0 1 0 0 6 3 3 0 0 0 0-6z",
        ["pause"] = "M8 5v14m8-14v14",
        ["play"] = "M7 4l13 8-13 8z",
        ["link"] = "M10 14a4 4 0 0 0 6 0l3-3a4 4 0 0 0-6-6l-1 1m2 4a4 4 0 0 0-6 0l-3 3a4 4 0 0 0 6 6l1-1",
        ["download"] = "M12 3v12m-5-5 5 5 5-5M4 21h16",
        ["external"] = "M14 4h6v6m0-6L10 14m8 0v6H4V6h6",
        ["inbox"] = "M3 13h5l2 3h4l2-3h5M5 5h14l2 8v6H3v-6z",
        ["loader"] = "M12 3a9 9 0 1 0 9 9"
    };

    public static string Path(string? name) =>
        name is not null && Paths.TryGetValue(name, out var path) ? path : Paths[Fallback];

    public static bool Exists(string name) => Paths.ContainsKey(name);

    /// <summary>Hele SVG-elementet. Uden label er ikonet skjult for skærmlæsere.</summary>
    public static string Svg(string? name, string? cssClass = null, string? label = null)
    {
        var classAttribute = string.IsNullOrEmpty(cssClass) ? string.Empty : $" class=\"{System.Net.WebUtility.HtmlEncode(cssClass)}\"";
        var accessibility = string.IsNullOrEmpty(label)
            ? " aria-hidden=\"true\" focusable=\"false\""
            : $" role=\"img\" aria-label=\"{System.Net.WebUtility.HtmlEncode(label)}\"";
        return $"<svg{classAttribute} viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.7\" " +
               $"stroke-linecap=\"round\" stroke-linejoin=\"round\"{accessibility}><path d=\"{Path(name)}\"/></svg>";
    }
}
