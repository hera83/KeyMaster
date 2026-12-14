using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace keymaster.Infrastructure.TagHelpers;

/// <summary>
/// Engangsvisning af en hemmelighed med kopiér-knap: &lt;km-secret-once label="API-nøgle" value="…" /&gt;.
/// Siden, der viser den, skal sende Cache-Control: no-store, og værdien må aldrig gemmes eller logges.
/// </summary>
[HtmlTargetElement("km-secret-once", TagStructure = TagStructure.WithoutEndTag)]
public class SecretOnceTagHelper : TagHelper
{
    public string Label { get; set; } = "Hemmelighed";

    public string Value { get; set; } = string.Empty;

    public string Warning { get; set; } = "Værdien vises kun denne ene gang. Kopiér den nu, og giv den direkte til modtageren.";

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var encoder = HtmlEncoder.Default;
        var id = "secret-" + Guid.NewGuid().ToString("N")[..10];

        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.AddClass("secret-once", encoder);
        output.Content.SetHtmlContent(
            $"<div class=\"notice warning\" role=\"status\">{Icons.Svg("alert")}<div>{encoder.Encode(Warning)}</div></div>" +
            $"<label for=\"{id}\">{encoder.Encode(Label)}</label>" +
            $"<div class=\"secret-field\"><input id=\"{id}\" class=\"mono\" type=\"text\" readonly value=\"{encoder.Encode(Value)}\" " +
            "autocomplete=\"off\" spellcheck=\"false\" data-select-on-focus />" +
            $"<button type=\"button\" class=\"btn\" data-copy-target=\"{id}\">{Icons.Svg("copy")}<span>Kopiér</span></button></div>");
    }
}
