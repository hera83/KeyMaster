using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace keymaster.Infrastructure.TagHelpers;

/// <summary>
/// Statuschip: &lt;km-badge tone="green" icon="check"&gt;Online&lt;/km-badge&gt;.
/// Teksten bærer altid betydningen. Farve og ikon er kun ekstra markeringer (aldrig kun farve).
/// </summary>
[HtmlTargetElement("km-badge")]
public class BadgeTagHelper : TagHelper
{
    /// <summary>green, amber, red, gray, blue eller plain.</summary>
    public string Tone { get; set; } = "gray";

    public string? Icon { get; set; }

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var text = (await output.GetChildContentAsync()).GetContent();
        var encoder = HtmlEncoder.Default;

        output.TagName = "span";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.AddClass("tag", encoder);
        output.AddClass(Tone, encoder);

        if (!string.IsNullOrWhiteSpace(Icon))
        {
            output.AddClass("has-icon", encoder);
            output.Content.SetHtmlContent(Icons.Svg(Icon) + text);
        }
        else
        {
            output.Content.SetHtmlContent(text);
        }
    }
}
