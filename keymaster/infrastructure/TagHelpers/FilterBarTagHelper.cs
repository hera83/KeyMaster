using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace keymaster.Infrastructure.TagHelpers;

/// <summary>Filterlinje over en liste: &lt;km-filter-bar label="Filtrér brugere"&gt;felter&lt;/km-filter-bar&gt;. Sender med GET til den samme side.</summary>
[HtmlTargetElement("km-filter-bar")]
public class FilterBarTagHelper : TagHelper
{
    public string Label { get; set; } = "Filtrér";

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var body = (await output.GetChildContentAsync()).GetContent();
        output.TagName = "form";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.AddClass("toolbar", HtmlEncoder.Default);
        output.Attributes.SetAttribute("method", "get");
        output.Attributes.SetAttribute("role", "search");
        output.Attributes.SetAttribute("aria-label", Label);
        output.Content.SetHtmlContent(body);
    }
}
