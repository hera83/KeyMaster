using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace keymaster.Infrastructure.TagHelpers;

/// <summary>Et KPI-kort: &lt;km-kpi label="Aktive API-nøgler" value="7" detail="…" icon="key" href="…" /&gt;.</summary>
[HtmlTargetElement("km-kpi", TagStructure = TagStructure.WithoutEndTag)]
public class KpiTagHelper : TagHelper
{
    public string Label { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;

    public string? Detail { get; set; }

    public string Icon { get; set; } = Icons.Fallback;

    /// <summary>Gør kortet til et link til siden med detaljerne.</summary>
    public string? Href { get; set; }

    /// <summary>green, amber, red eller tom. Farven er kun en ekstra markering. Teksten bærer betydningen.</summary>
    public string? Tone { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var encoder = HtmlEncoder.Default;
        output.TagName = string.IsNullOrWhiteSpace(Href) ? "div" : "a";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.AddClass("card", encoder);
        output.AddClass("metric", encoder);
        if (!string.IsNullOrWhiteSpace(Tone))
        {
            output.AddClass(Tone, encoder);
        }
        if (!string.IsNullOrWhiteSpace(Href))
        {
            output.Attributes.SetAttribute("href", Href);
        }

        var detail = string.IsNullOrWhiteSpace(Detail) ? string.Empty : $"<small>{encoder.Encode(Detail)}</small>";
        output.Content.SetHtmlContent(
            $"<div class=\"symbol\">{Icons.Svg(Icon)}</div>" +
            $"<div><div class=\"strong\">{encoder.Encode(Label)}</div><strong>{encoder.Encode(Value)}</strong>{detail}</div>");
    }
}
