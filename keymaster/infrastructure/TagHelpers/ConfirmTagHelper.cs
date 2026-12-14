using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace keymaster.Infrastructure.TagHelpers;

/// <summary>
/// En knap, der åbner en bekræftelsesdialog før en handling (ConfirmAction):
/// &lt;km-confirm action="/Users/Delete/…" button-text="Slet" title="Slet bruger" consequence="…" require-reason="true" confirm-value="drift1" /&gt;.
/// Dialogen poster en formular med anti-forgery-token til action. Begrundelsen sendes som Reason og det indtastede navn som ConfirmValue.
/// Serveren skal selv kontrollere begge, for dialogen er kun en hjælp i browseren.
/// </summary>
[HtmlTargetElement("km-confirm")]
public class ConfirmTagHelper(IHtmlGenerator htmlGenerator) : TagHelper
{
    public const string ReasonField = "Reason";
    public const string ConfirmValueField = "ConfirmValue";

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    public string Action { get; set; } = string.Empty;

    public string ButtonText { get; set; } = "Udfør";

    public string? ButtonIcon { get; set; }

    /// <summary>Klasser på knappen, der åbner dialogen. Standard er en farlig knap.</summary>
    public string ButtonClass { get; set; } = "btn danger";

    public string Title { get; set; } = "Bekræft";

    /// <summary>Hvad der sker, og om det kan fortrydes.</summary>
    public string Consequence { get; set; } = string.Empty;

    /// <summary>Teksten på knappen, der udfører handlingen. Standard er ButtonText.</summary>
    public string? ConfirmText { get; set; }

    /// <summary>danger eller primary.</summary>
    public string Tone { get; set; } = "danger";

    public bool RequireReason { get; set; }

    /// <summary>Er den sat, skal brugeren skrive værdien (fx navnet) for at bekræfte.</summary>
    public string? ConfirmValue { get; set; }

    public string? DialogId { get; set; }

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var extraFields = (await output.GetChildContentAsync()).GetContent();
        var encoder = HtmlEncoder.Default;
        var id = DialogId ?? "confirm-" + Guid.NewGuid().ToString("N")[..10];
        var antiforgery = ToHtml(htmlGenerator.GenerateAntiforgery(ViewContext));

        var reason = RequireReason
            ? $"<div class=\"field\"><label for=\"{id}-reason\">Begrundelse</label>" +
              $"<textarea id=\"{id}-reason\" name=\"{ReasonField}\" required minlength=\"3\" maxlength=\"1000\" rows=\"3\"></textarea>" +
              "<p class=\"muted tiny\">Begrundelsen gemmes i revisionsloggen.</p></div>"
            : string.Empty;

        var confirmValue = string.IsNullOrWhiteSpace(ConfirmValue)
            ? string.Empty
            : $"<div class=\"field\"><label for=\"{id}-value\">Skriv <strong>{encoder.Encode(ConfirmValue)}</strong> for at bekræfte</label>" +
              $"<input id=\"{id}-value\" name=\"{ConfirmValueField}\" type=\"text\" required autocomplete=\"off\" spellcheck=\"false\" /></div>";

        output.TagName = null;
        output.Content.SetHtmlContent(
            $"<button type=\"button\" class=\"{encoder.Encode(ButtonClass)}\" commandfor=\"{id}\" command=\"show-modal\">" +
            $"{(ButtonIcon is null ? string.Empty : Icons.Svg(ButtonIcon))}{encoder.Encode(ButtonText)}</button>" +
            $"<dialog id=\"{id}\" class=\"dialog\" aria-labelledby=\"{id}-title\">" +
            $"<form method=\"post\" action=\"{encoder.Encode(Action)}\">{antiforgery}" +
            $"<div class=\"dialog-head\"><h2 id=\"{id}-title\">{encoder.Encode(Title)}</h2>" +
            $"<button type=\"button\" class=\"iconbtn\" commandfor=\"{id}\" command=\"close\" aria-label=\"Luk\">{Icons.Svg("x")}</button></div>" +
            $"<div class=\"dialog-content\"><div class=\"notice {(Tone == "danger" ? "danger" : "info")}\">{Icons.Svg(Tone == "danger" ? "alert" : "info")}" +
            $"<div>{encoder.Encode(Consequence)}</div></div>{reason}{confirmValue}{extraFields}</div>" +
            $"<div class=\"dialog-foot\"><button type=\"button\" class=\"btn\" commandfor=\"{id}\" command=\"close\">Annullér</button>" +
            $"<button type=\"submit\" class=\"btn {encoder.Encode(Tone)}\">{encoder.Encode(ConfirmText ?? ButtonText)}</button></div>" +
            "</form></dialog>");
    }

    private static string ToHtml(IHtmlContent content)
    {
        using var writer = new StringWriter();
        content.WriteTo(writer, HtmlEncoder.Default);
        return writer.ToString();
    }
}
