using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace keymaster.Infrastructure.TagHelpers;

/// <summary>
/// En linjegraf som SVG, tegnet på serveren uden JavaScript og uden inline-styles: &lt;km-line-chart id="…" chart="@Model.Chart" /&gt;.
/// Gitter og akser er tynde og afdæmpede, linjerne 2 px, og en periode uden værdi giver et hul. Hver periode har et usynligt
/// område med en title (tooltip med alle serier), forklaringen nævner serierne med navn, og tallene står også i en tabel
/// (&lt;details&gt;), så intet kun vises med farve eller hover.
/// </summary>
[HtmlTargetElement("km-line-chart", TagStructure = TagStructure.WithoutEndTag)]
public class LineChartTagHelper : TagHelper
{
    // Tæt på den bredde, grafen vises i (et kort i en række med tre), så teksterne har en læsbar størrelse.
    private const double Width = 380;
    private const double Height = 170;
    private const double Left = 54;
    private const double Right = 8;
    private const double Top = 8;
    private const double Bottom = 20;

    /// <summary>Unikt id på siden. Bruges til title og beskrivelse.</summary>
    public string Id { get; set; } = "chart";

    public LineChart? Chart { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var chart = Chart ?? new LineChart();
        var e = HtmlEncoder.Default;
        output.TagName = "figure";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "line-chart");

        var count = Math.Max(1, chart.PeriodLabels.Count);
        var plotWidth = Width - Left - Right;
        var plotHeight = Height - Top - Bottom;
        var band = plotWidth / count;
        var range = chart.YMax - chart.YMin <= 0 ? 1 : chart.YMax - chart.YMin;
        double X(int index) => Left + band * (index + 0.5);
        double Y(double value) => Top + plotHeight * (1 - (Math.Clamp(value, chart.YMin, chart.YMax) - chart.YMin) / range);

        var svg = new StringBuilder();
        svg.Append($"<svg class=\"chart\" viewBox=\"0 0 {N(Width)} {N(Height)}\" role=\"img\" aria-labelledby=\"{e.Encode(Id)}-title {e.Encode(Id)}-desc\">");
        svg.Append($"<title id=\"{e.Encode(Id)}-title\">{e.Encode(chart.Title)}</title>");
        svg.Append($"<desc id=\"{e.Encode(Id)}-desc\">{e.Encode(chart.Summary)}</desc>");

        // Gitter og y-aksens tekster.
        foreach (var (value, label) in chart.YTicks)
        {
            var y = Y(value);
            svg.Append($"<line class=\"gridline\" x1=\"{N(Left)}\" x2=\"{N(Width - Right)}\" y1=\"{N(y)}\" y2=\"{N(y)}\" />");
            svg.Append($"<text class=\"y-tick\" x=\"{N(Left - 6)}\" y=\"{N(y + 3)}\" text-anchor=\"end\">{e.Encode(label)}</text>");
        }

        foreach (var (index, label) in chart.XTicks)
        {
            svg.Append($"<text class=\"x-tick\" x=\"{N(X(index))}\" y=\"{N(Height - 5)}\" text-anchor=\"middle\">{e.Encode(label)}</text>");
        }

        // Linjerne: én sti pr. sammenhængende stykke. Et enkelt punkt uden naboer bliver en prik.
        foreach (var series in chart.Series)
        {
            var path = new StringBuilder();
            var dots = new StringBuilder();
            for (var i = 0; i < series.Values.Count && i < count; i++)
            {
                if (series.Values[i] is not { } value)
                {
                    continue;
                }

                var previous = i > 0 && series.Values[i - 1] is not null;
                var next = i + 1 < series.Values.Count && series.Values[i + 1] is not null;
                path.Append(previous ? " L" : " M").Append(N(X(i))).Append(' ').Append(N(Y(value)));
                if (!previous && !next)
                {
                    dots.Append($"<circle class=\"dot {e.Encode(series.CssClass)}\" cx=\"{N(X(i))}\" cy=\"{N(Y(value))}\" r=\"4\" />");
                }
            }

            if (path.Length > 0)
            {
                svg.Append($"<path class=\"series {e.Encode(series.CssClass)}\" d=\"{path.ToString().Trim()}\" />");
            }

            svg.Append(dots);
        }

        // Et usynligt område pr. periode med alle serier i tooltippen. Større end linjen, så den er let at ramme.
        for (var i = 0; i < count; i++)
        {
            var tip = new StringBuilder(i < chart.PeriodLabels.Count ? chart.PeriodLabels[i] : string.Empty);
            foreach (var series in chart.Series)
            {
                tip.Append('\n').Append(series.Name).Append(": ").Append(i < series.ValueLabels.Count ? series.ValueLabels[i] : "–");
            }

            svg.Append($"<rect class=\"hit\" x=\"{N(Left + band * i)}\" y=\"{N(Top)}\" width=\"{N(band)}\" height=\"{N(plotHeight)}\"><title>{e.Encode(tip.ToString())}</title></rect>");
        }

        svg.Append("</svg>");

        var legend = new StringBuilder("<ul class=\"chart-legend\">");
        foreach (var series in chart.Series)
        {
            legend.Append($"<li><span class=\"key {e.Encode(series.CssClass)}\" aria-hidden=\"true\"></span>{e.Encode(series.Name)} <b>{e.Encode(series.Total)}</b></li>");
        }

        legend.Append("</ul>");

        var table = new StringBuilder("<details class=\"chart-table\"><summary>Vis tallene som tabel</summary><div class=\"table-wrap\"><table>");
        table.Append($"<caption class=\"visually-hidden\">{e.Encode(chart.Title)}</caption><thead><tr><th scope=\"col\">{e.Encode(chart.PeriodHeader)}</th>");
        foreach (var series in chart.Series)
        {
            table.Append($"<th scope=\"col\">{e.Encode(series.Name)}</th>");
        }

        table.Append("</tr></thead><tbody>");
        for (var i = count - 1; i >= 0; i--)
        {
            table.Append($"<tr><th scope=\"row\">{e.Encode(i < chart.PeriodLabels.Count ? chart.PeriodLabels[i] : string.Empty)}</th>");
            foreach (var series in chart.Series)
            {
                table.Append($"<td>{e.Encode(i < series.ValueLabels.Count ? series.ValueLabels[i] : "–")}</td>");
            }

            table.Append("</tr>");
        }

        table.Append("</tbody></table></div></details>");
        output.Content.SetHtmlContent(svg.ToString() + legend + table);
    }

    private static string N(double value) => value.ToString("0.#", CultureInfo.InvariantCulture);
}
