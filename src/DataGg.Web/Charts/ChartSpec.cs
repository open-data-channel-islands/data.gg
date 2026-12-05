using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace DataGg.Web.Charts;

/// <summary>
/// A chart described as plain data. It is written into the page as JSON and drawn by
/// wwwroot/js/site.js, so styling and behaviour live in one place rather than per chart.
/// </summary>
public class ChartSpec
{
    public string Id { get; set; }

    /// <summary>Used for the exported image and for screen readers; the page heading names the chart on screen.</summary>
    public string Title { get; set; }

    /// <summary>"line", "area", "column" or "bar" (horizontal bars, for rankings with long names).</summary>
    public string Kind { get; set; } = "line";

    public bool Stacked { get; set; }

    /// <summary>"datetime" (points are [unix ms, value]) or "category" (values line up with <see cref="Categories"/>).</summary>
    public string XType { get; set; } = "datetime";

    public string[] Categories { get; set; }

    /// <summary>How a date is worded in tooltips and tables: "year", "quarter" or "month".</summary>
    public string XFormat { get; set; } = "year";

    /// <summary>What a category chart's categories are ("Parish", "Sector"), used to head the table view.</summary>
    public string XTitle { get; set; }

    public string YTitle { get; set; }
    public string Prefix { get; set; }
    public string Suffix { get; set; }
    public int Decimals { get; set; }

    /// <summary>Draw one small chart per series, on a shared scale, instead of one crowded chart.</summary>
    public bool Multiples { get; set; }

    /// <summary>Colour only the last N series and grey the rest (used for year-on-year lines).</summary>
    public int HighlightLast { get; set; }

    public List<ChartSeries> Series { get; set; } = [];

    /// <summary>A caveat shown under the chart.</summary>
    [JsonIgnore]
    public string Note { get; set; }

    /// <summary>The data files this chart is drawn from, used to show its source and last update.</summary>
    [JsonIgnore]
    public string[] DataFiles { get; set; } = [];
}

public class ChartSeries
{
    public string Name { get; set; }

    /// <summary>[x, y] pairs for a datetime chart, or plain values for a category chart.</summary>
    public List<object> Data { get; set; } = [];
}

/// <summary>Where a chart's data comes from, shown beneath it.</summary>
public class ChartSource
{
    public string Name { get; set; }
    public string SourceUrl { get; set; }
    public string SourceHost { get; set; }
    public System.DateTime? Updated { get; set; }
    public System.DateTime? DataTo { get; set; }
    public string Notes { get; set; }
    public string ViewUrl { get; set; }
    public string JsonUrl { get; set; }
}

public class ChartViewModel
{
    /// <summary>The chart's name in the catalog, which is what an embed asks for.</summary>
    public string Name { get; set; }

    public ChartSpec Spec { get; set; }
    public string Json { get; set; }
    public List<ChartSource> Sources { get; set; } = [];

    /// <summary>The chart's own address (its topic page and section), for the Share link; null when it has none.</summary>
    public string ShareUrl { get; set; }
}
