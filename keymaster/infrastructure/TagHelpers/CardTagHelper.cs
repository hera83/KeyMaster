using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace keymaster.Infrastructure.TagHelpers;

/// <summary>Et kort med valgfri overskrift og link: &lt;km-card title="…" link-text="Se alle" link-href="…"&gt;indhold&lt;/km-card&gt;.</summary>
[HtmlTargetElement("km-card")]
public class CardTagHelper : TagHelper
{
    public string? Title { get; set; }

    public string? LinkText { get; set; }

    public string? LinkHref { get; set; }

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var body = (await output.GetChildContentAsync()).GetContent();
        var encoder = HtmlEncoder.Default;

        output.TagName = "section";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.AddClass("card", encoder);

        var head = string.Empty;
        if (!string.IsNullOrWhiteSpace(Title))
        {
            head = $"<div class=\"card-head\"><h2>{encoder.Encode(Title)}</h2>";
            if (!string.IsNullOrWhiteSpace(LinkText) && !string.IsNullOrWhiteSpace(LinkHref))
            {
                head += $"<a href=\"{encoder.Encode(LinkHref)}\">{encoder.Encode(LinkText)}</a>";
            }
            head += "</div>";
        }

        output.Content.SetHtmlContent(head + body);
    }
}
