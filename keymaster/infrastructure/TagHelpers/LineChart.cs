namespace keymaster.Infrastructure.TagHelpers;

/// <summary>
/// En linjegraf til <see cref="LineChartTagHelper"/>: værdier pr. periode for op til tre serier på én akse. Alle tekster er
/// færdigformaterede, så tag helperen kun tegner. Perioder uden værdi (null) giver et hul i linjen.
/// </summary>
public class LineChart
{
    /// <summary>Overskriften, som skærmlæsere hører (grafens navn).</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Opsummeringen i ord, som skærmlæsere hører, fx tallene pr. serie og dækningen.</summary>
    public string Summary { get; set; } = string.Empty;

    public double YMin { get; set; }
    public double YMax { get; set; } = 100;

    /// <summary>Gitterlinjerne med deres tekst, fx (99.5, "99,5 %").</summary>
    public List<(double Value, string Label)> YTicks { get; set; } = [];

    /// <summary>Teksterne under x-aksen: periodens indeks og teksten, fx (6, "12:00").</summary>
    public List<(int Index, string Label)> XTicks { get; set; } = [];

    /// <summary>Én tekst pr. periode til tooltip og tabel, fx "14.12 12:00–13:00".</summary>
    public List<string> PeriodLabels { get; set; } = [];

    public List<LineChartSeries> Series { get; set; } = [];

    /// <summary>Overskriften på periodekolonnen i tabellen.</summary>
    public string PeriodHeader { get; set; } = "Periode";
}

/// <summary>Én serie i en <see cref="LineChart"/>. Farven følger serien (CssClass), aldrig rækkefølgen i et filter.</summary>
public class LineChartSeries
{
    public string Name { get; set; } = string.Empty;

    /// <summary>series-1, series-2 eller series-3 (farverne står i site.css og er valideret for begge temaer).</summary>
    public string CssClass { get; set; } = "series-1";

    public List<double?> Values { get; set; } = [];

    /// <summary>Værdien som tekst pr. periode (tooltip og tabel), fx "99,5 % (12 målinger)" eller "ingen målinger".</summary>
    public List<string> ValueLabels { get; set; } = [];

    /// <summary>Seriens tal i forklaringen, fx "99,7 %".</summary>
    public string Total { get; set; } = string.Empty;
}
