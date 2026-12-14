using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace keymaster.Infrastructure.TagHelpers;

/// <summary>
/// Faner som links: &lt;km-tabs label="Service"&gt;&lt;a class="tab" asp-action="…" km-active="true"&gt;…&lt;/a&gt;&lt;/km-tabs&gt;.
/// Hver fane er en side, så fanerne virker uden JavaScript og kan bogmærkes.
/// </summary>
[HtmlTargetElement("km-tabs")]
public class TabsTagHelper : TagHelper
{
    public string Label { get; set; } = "Faner";

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var body = (await output.GetChildContentAsync()).GetContent();
        output.TagName = "nav";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.AddClass("tabs", HtmlEncoder.Default);
        output.Attributes.SetAttribute("aria-label", Label);
        output.Content.SetHtmlContent(body);
    }
}
