using Microsoft.AspNetCore.Razor.TagHelpers;

namespace keymaster.Infrastructure.TagHelpers;

/// <summary>&lt;km-icon name="key" /&gt; giver et SVG-ikon. Med label læses det op, ellers er det skjult for skærmlæsere.</summary>
[HtmlTargetElement("km-icon", TagStructure = TagStructure.WithoutEndTag)]
public class IconTagHelper : TagHelper
{
    public string Name { get; set; } = Icons.Fallback;

    public string? Label { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var cssClass = output.Attributes.TryGetAttribute("class", out var attribute) ? attribute.Value?.ToString() : null;
        output.TagName = null;
        output.Attributes.Clear();
        output.Content.SetHtmlContent(Icons.Svg(Name, cssClass, Label));
    }
}
