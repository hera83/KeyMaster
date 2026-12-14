using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace keymaster.Infrastructure.TagHelpers;

/// <summary>km-active="true" på et link giver klassen active og aria-current="page" (faner og menupunkter).</summary>
[HtmlTargetElement("a", Attributes = "km-active")]
public class ActiveLinkTagHelper : TagHelper
{
    public bool KmActive { get; set; }

    // Efter AnchorTagHelper, så href allerede er sat.
    public override int Order => 10;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        if (KmActive)
        {
            output.AddClass("active", HtmlEncoder.Default);
            output.Attributes.SetAttribute("aria-current", "page");
        }
    }
}
