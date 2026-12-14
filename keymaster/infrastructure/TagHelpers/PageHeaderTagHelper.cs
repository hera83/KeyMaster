using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace keymaster.Infrastructure.TagHelpers;

/// <summary>
/// Sidens overskrift: &lt;km-page-header title="…" description="…"&gt;knapper&lt;/km-page-header&gt;.
/// Indholdet bliver sidens handlinger til højre.
/// </summary>
[HtmlTargetElement("km-page-header")]
public class PageHeaderTagHelper : TagHelper
{
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var actions = (await output.GetChildContentAsync()).GetContent();
        var encoder = HtmlEncoder.Default;

        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.AddClass("page-head", encoder);

        var html = $"<div><h1>{encoder.Encode(Title)}</h1>";
        if (!string.IsNullOrWhiteSpace(Description))
        {
            html += $"<p class=\"muted\">{encoder.Encode(Description)}</p>";
        }
        html += "</div>";
        if (!string.IsNullOrWhiteSpace(actions))
        {
            html += $"<div class=\"page-actions\">{actions}</div>";
        }

        output.Content.SetHtmlContent(html);
    }
}
