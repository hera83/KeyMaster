using System.Globalization;
using System.Text.Encodings.Web;
using keymaster.Infrastructure.Time;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace keymaster.Infrastructure.TagHelpers;

/// <summary>
/// Viser et UTC-tidspunkt i KeyMasters tidszone: &lt;km-time value="@Model.CreatedAt" format="datetime" fallback="Aldrig" /&gt;.
/// format er datetime (standard), date, time eller full. Giver &lt;time datetime="…Z"&gt; med den fulde tid i title.
/// </summary>
[HtmlTargetElement("km-time", TagStructure = TagStructure.WithoutEndTag)]
public class TimeTagHelper(DisplayTimeZone displayTimeZone) : TagHelper
{
    public DateTime? Value { get; set; }

    public string Format { get; set; } = "datetime";

    public string Fallback { get; set; } = "–";

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagMode = TagMode.StartTagAndEndTag;
        if (Value is null)
        {
            output.TagName = "span";
            output.Content.SetContent(Fallback);
            return;
        }

        var utc = DisplayTimeZone.AsUtc(Value.Value);
        var format = Format switch
        {
            "date" => DisplayTimeZone.DateFormat,
            "time" => DisplayTimeZone.TimeFormat,
            "full" => DisplayTimeZone.FullFormat,
            _ => DisplayTimeZone.DateTimeFormat
        };

        output.TagName = "time";
        output.Attributes.SetAttribute("datetime", utc.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture));
        output.Attributes.SetAttribute("title", $"{displayTimeZone.Format(utc, DisplayTimeZone.FullFormat)} ({displayTimeZone.Id})");
        output.Content.SetContent(displayTimeZone.Format(utc, format));
    }
}
