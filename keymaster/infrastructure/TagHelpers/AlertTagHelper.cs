using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace keymaster.Infrastructure.TagHelpers;

/// <summary>Besked i en ramme: &lt;km-alert tone="warning" title="…"&gt;tekst&lt;/km-alert&gt;.</summary>
[HtmlTargetElement("km-alert")]
public class AlertTagHelper : TagHelper
{
    /// <summary>info, success, warning eller danger.</summary>
    public string Tone { get; set; } = "info";

    public string? Title { get; set; }

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var body = (await output.GetChildContentAsync()).GetContent();
        var encoder = HtmlEncoder.Default;

        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.AddClass("notice", encoder);
        output.AddClass(Tone, encoder);
        output.Attributes.SetAttribute("role", Tone == "danger" ? "alert" : "status");

        var icon = Tone switch
        {
            "success" => "check",
            "warning" or "danger" => "alert",
            _ => "info"
        };
        var title = string.IsNullOrWhiteSpace(Title) ? string.Empty : $"<strong>{encoder.Encode(Title)}</strong> ";
        output.Content.SetHtmlContent($"{Icons.Svg(icon)}<div>{title}{body}</div>");
    }
}
