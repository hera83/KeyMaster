using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace keymaster.Infrastructure.TagHelpers;

/// <summary>
/// Standardtilstande: &lt;km-state kind="empty" title="Ingen services" icon="server"&gt;forklaring og knapper&lt;/km-state&gt;.
/// kind er empty, loading, denied, stale, not-configured eller error. Uden title og indhold bruges standardteksten.
/// </summary>
[HtmlTargetElement("km-state")]
public class StateTagHelper : TagHelper
{
    public string Kind { get; set; } = "empty";

    public string? Title { get; set; }

    public string? Icon { get; set; }

    /// <summary>Giver knappen "Prøv igen" med linket.</summary>
    public string? RetryHref { get; set; }

    private static readonly Dictionary<string, (string Icon, string Title, string Text)> Defaults = new()
    {
        ["empty"] = ("inbox", "Ingen data", "Der er ikke noget at vise endnu."),
        ["loading"] = ("loader", "Indlæser…", "Vent et øjeblik."),
        ["denied"] = ("lock", "Ingen adgang", "Din rolle giver ikke adgang til det her. Kontakt en administrator, hvis du skal bruge det."),
        ["stale"] = ("clock", "Forældede data", "Data er ikke blevet opdateret for nylig, så de viste værdier kan være forældede."),
        ["not-configured"] = ("settings", "Ikke konfigureret", "Funktionen er ikke sat op endnu."),
        ["error"] = ("alert", "Der opstod en fejl", "Data kunne ikke hentes. Prøv igen om lidt.")
    };

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var body = (await output.GetChildContentAsync()).GetContent();
        var encoder = HtmlEncoder.Default;
        var defaults = Defaults.GetValueOrDefault(Kind, Defaults["empty"]);

        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.AddClass("state", encoder);
        output.AddClass("state-" + (Defaults.ContainsKey(Kind) ? Kind : "empty"), encoder);
        output.Attributes.SetAttribute("role", Kind == "error" ? "alert" : "status");
        if (Kind == "loading")
        {
            output.Attributes.SetAttribute("aria-busy", "true");
        }

        var text = string.IsNullOrWhiteSpace(body) ? $"<p>{encoder.Encode(defaults.Text)}</p>" : body;
        var retry = string.IsNullOrWhiteSpace(RetryHref)
            ? string.Empty
            : $"<p><a class=\"btn\" href=\"{encoder.Encode(RetryHref)}\">{Icons.Svg("refresh")}Prøv igen</a></p>";

        output.Content.SetHtmlContent(
            $"<div class=\"state-icon\">{Icons.Svg(Icon ?? defaults.Icon)}</div>" +
            $"<h2>{encoder.Encode(Title ?? defaults.Title)}</h2>" +
            $"<div class=\"state-text\">{text}</div>{retry}");
    }
}
