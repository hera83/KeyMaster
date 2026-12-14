using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.AspNetCore.WebUtilities;

namespace keymaster.Infrastructure.TagHelpers;

/// <summary>
/// Paging under en liste: &lt;km-pager page="2" page-size="50" total-count="430" /&gt;.
/// Links bevarer sidens øvrige query-parametre (fx filtre) og skifter kun parameteren page.
/// </summary>
[HtmlTargetElement("km-pager", TagStructure = TagStructure.WithoutEndTag)]
public class PagerTagHelper : TagHelper
{
    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 50;

    public int TotalCount { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var pageSize = Math.Max(1, PageSize);
        var totalPages = Math.Max(1, (int)Math.Ceiling(TotalCount / (double)pageSize));
        var page = Math.Clamp(Page, 1, totalPages);
        var encoder = HtmlEncoder.Default;

        output.TagName = "nav";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.AddClass("pager", encoder);
        output.Attributes.SetAttribute("aria-label", "Sider");

        var summary = $"<span class=\"muted small\">Side {page} af {totalPages} · {TotalCount} i alt</span>";
        if (totalPages == 1)
        {
            output.Content.SetHtmlContent(summary);
            return;
        }

        output.Content.SetHtmlContent(
            Link(page - 1, page > 1, "Forrige", "prev") + summary + Link(page + 1, page < totalPages, "Næste", "next"));
    }

    private string Link(int targetPage, bool enabled, string text, string rel)
    {
        if (!enabled)
        {
            return $"<span class=\"btn disabled\" aria-disabled=\"true\">{text}</span>";
        }

        var request = ViewContext.HttpContext.Request;
        var query = QueryHelpers.ParseQuery(request.QueryString.Value);
        var builder = new QueryBuilder();
        foreach (var (key, values) in query.Where(x => !string.Equals(x.Key, "page", StringComparison.OrdinalIgnoreCase)))
        {
            foreach (var value in values)
            {
                builder.Add(key, value ?? string.Empty);
            }
        }
        builder.Add("page", targetPage.ToString());

        var href = request.PathBase + request.Path + builder.ToQueryString();
        return $"<a class=\"btn\" rel=\"{rel}\" href=\"{HtmlEncoder.Default.Encode(href)}\">{text}</a>";
    }
}
