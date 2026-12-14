using System.Text.Encodings.Web;
using keymaster.Extensions;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace keymaster.Infrastructure.TagHelpers;

/// <summary>&lt;km-flash /&gt; viser beskeder, som controlleren har lagt i TempData med SetSuccess/SetError.</summary>
[HtmlTargetElement("km-flash", TagStructure = TagStructure.WithoutEndTag)]
public class FlashTagHelper : TagHelper
{
    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var encoder = HtmlEncoder.Default;
        var success = ViewContext.TempData.TakeSuccess();
        var error = ViewContext.TempData.TakeError();

        output.TagName = null;
        var html = string.Empty;
        if (!string.IsNullOrWhiteSpace(success))
        {
            html += $"<div class=\"notice success flash\" role=\"status\">{Icons.Svg("check")}<div>{encoder.Encode(success)}</div></div>";
        }
        if (!string.IsNullOrWhiteSpace(error))
        {
            html += $"<div class=\"notice danger flash\" role=\"alert\">{Icons.Svg("alert")}<div>{encoder.Encode(error)}</div></div>";
        }

        output.Content.SetHtmlContent(html);
    }
}
