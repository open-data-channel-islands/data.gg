using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using DataGg.Core.Types;
using DataGg.Web.Charts;
using DataGg.Web.Services;
using Microsoft.AspNetCore.Http;

namespace DataGg.Web.Reports;

/// <summary>
/// What a report should hold. Nothing chosen at a level means everything at that level, so an empty
/// request is the whole site: every topic, every dataset, with figures, charts and tables for all years.
/// </summary>
public class ReportRequest
{
    /// <summary>Whole topics, by URL stub ("Housing").</summary>
    public HashSet<string> Topics { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Single datasets, by API name ("houses/local_rents").</summary>
    public HashSet<string> Datasets { get; } = new(StringComparer.OrdinalIgnoreCase);

    public bool Figures { get; set; } = true;
    public bool Charts { get; set; } = true;
    public bool Tables { get; set; } = true;

    public int? From { get; set; }
    public int? To { get; set; }

    public bool Everything => Topics.Count == 0 && Datasets.Count == 0;
    public bool HasPeriod => From != null || To != null;

    /// <summary>Reads ?t=Housing&amp;d=economy/gdp&amp;show=charts&amp;show=tables&amp;from=2010&amp;to=2020.</summary>
    public static ReportRequest Parse(IQueryCollection query)
    {
        var request = new ReportRequest();

        foreach (var topic in Values(query, "t")) request.Topics.Add(topic);
        foreach (var dataset in Values(query, "d")) request.Datasets.Add(dataset.Trim('/'));

        var show = Values(query, "show").Select(s => s.ToLowerInvariant()).ToHashSet();
        if (show.Count > 0)
        {
            request.Figures = show.Contains("figures");
            request.Charts = show.Contains("charts");
            request.Tables = show.Contains("tables");
        }

        request.From = Year(query["from"]);
        request.To = Year(query["to"]);
        if (request.From > request.To) (request.From, request.To) = (request.To, request.From);

        return request;
    }

    /// <summary>The same choice always gives the same key, whatever order it was asked for in.</summary>
    public string Key() => string.Join("|",
        string.Join(",", Topics.Select(t => t.ToLowerInvariant()).Order()),
        string.Join(",", Datasets.Select(d => d.ToLowerInvariant()).Order()),
        Figures, Charts, Tables, From, To);

    private static IEnumerable<string> Values(IQueryCollection query, string name) =>
        query[name].SelectMany(v => (v ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

    private static int? Year(string text) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var year) && year is >= 1800 and <= 2200 ? year : null;
}

public record ReportChart(string Heading, string Note, string Svg, double Height, bool Archived);

/// <param name="Keyed">The first column says what each row is (a period or a name), so it is repeated when the table is split.</param>
public record ReportTable(string[] Columns, bool[] Numeric, List<string[]> Rows, int AllRows, bool Keyed);

public class ReportDataset
{
    public DatasetEntry Entry { get; init; }
    public List<ReportChart> Charts { get; } = [];
    public ReportTable Table { get; set; }
}

public class ReportTopic
{
    public DataCategoryDto Category { get; init; }
    public List<Fact> Figures { get; } = [];
    public List<ReportDataset> Datasets { get; } = [];

    /// <summary>Charts on the topic's page that draw on other topics' data.</summary>
    public List<ReportChart> OtherCharts { get; } = [];
}

public class ReportModel
{
    public string Title { get; init; }
    public string Subtitle { get; init; }
    public ReportRequest Request { get; init; }
    public DateTime Generated { get; init; }
    public List<ReportTopic> Topics { get; init; }

    public int DatasetCount => Topics.Sum(t => t.Datasets.Count);
}

/// <summary>Gathers what a report asks for: the chosen datasets, the charts and figures drawn from them, and their rows.</summary>
public partial class ReportBuilder
{
    private static readonly CultureInfo Gb = CultureInfo.GetCultureInfo("en-GB");

    private readonly CacheManager _cacheManager;
    private readonly DatasetCatalog _datasets;

    public ReportBuilder(CacheManager cacheManager, DatasetCatalog datasets)
    {
        _cacheManager = cacheManager;
        _datasets = datasets;
    }

    /// <summary>Every dataset a report can hold. The live boards are left out: a report of them would be out of date at once.</summary>
    public async Task<List<DatasetEntry>> Available() =>
        (await _datasets.All()).Where(e => !e.DataSet.Live && e.DataSet.CurrentDataJson?.Json != null).ToList();

    /// <summary>The report, or null when the request matches no dataset.</summary>
    public async Task<ReportModel> Build(ReportRequest request, DateTime now)
    {
        var available = await Available();
        var chosen = request.Everything
            ? available
            : available.Where(e => request.Topics.Contains(e.Category.Stub) || request.Datasets.Contains(e.Id)).ToList();

        if (chosen.Count == 0) return null;

        var data = await _cacheManager.DataCache.Get();
        var chosenFiles = chosen.Select(e => e.DataSet.Filename).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var facts = Facts.Build(data, request.HasPeriod ? new FactRange { From = request.From, To = request.To } : new FactRange { Years = 1 }, now)
            .Where(f => !f.Stale && f.Url != null)
            .ToLookup(f => f.Url, StringComparer.OrdinalIgnoreCase);

        var topics = new List<ReportTopic>();

        foreach (var group in chosen.GroupBy(e => e.Category.Stub))
        {
            var topic = new ReportTopic { Category = group.First().Category };
            topic.Datasets.AddRange(group.Select(e => new ReportDataset { Entry = e }));

            foreach (var section in ChartPages.Find(group.Key)?.Sections ?? [])
            {
                ChartSpec spec;
                try
                {
                    spec = ChartCatalog.Build(section.Chart, data);
                }
                catch (Exception e)
                {
                    Serilog.Log.Warning(e, "Report left out chart {Chart}", section.Chart);
                    continue;
                }

                // a chart sits with the first chosen dataset it is drawn from
                var home = topic.Datasets.FirstOrDefault(d => spec.DataFiles.Contains(d.Entry.DataSet.Filename, StringComparer.OrdinalIgnoreCase));
                if (home == null && (spec.DataFiles.Length == 0 || !spec.DataFiles.All(chosenFiles.Contains))) continue;

                if (request.Figures) topic.Figures.AddRange(facts[$"/Charts/{group.Key}#{section.Id}"]);
                if (!request.Charts || !InPeriod(spec, request)) continue;

                var svg = ChartSvg.Render(spec);
                var archived = spec.DataFiles.Length > 0 && spec.DataFiles.All(f => available.Any(e => e.DataSet.Stale != null && string.Equals(e.DataSet.Filename, f, StringComparison.OrdinalIgnoreCase)));
                var chart = new ReportChart(section.Heading, spec.Note, svg, SvgHeight(svg), archived);

                (home?.Charts ?? topic.OtherCharts).Add(chart);
            }

            if (request.Tables)
            {
                foreach (var dataset in topic.Datasets)
                {
                    try
                    {
                        dataset.Table = Table(dataset.Entry.DataSet.CurrentDataJson.Json, request);
                    }
                    catch (Exception e)
                    {
                        Serilog.Log.Warning(e, "Report left out the table for {Dataset}", dataset.Entry.Id);
                    }
                }
            }

            topics.Add(topic);
        }

        var (title, subtitle) = Describe(request, chosen, available, topics);

        return new ReportModel { Title = title, Subtitle = subtitle, Request = request, Generated = now, Topics = topics };
    }

    private static (string Title, string Subtitle) Describe(ReportRequest request, List<DatasetEntry> chosen,
        List<DatasetEntry> available, List<ReportTopic> topics)
    {
        if (chosen.Count == available.Count) return ("Guernsey in data", $"Every topic on data.gg: {chosen.Count} datasets across {topics.Count} topics");

        if (chosen.Count == 1) return (chosen[0].DataSet.Name, $"{chosen[0].Category.Name}, Guernsey");

        if (topics.Count == 1)
        {
            var name = topics[0].Category.Name;
            var whole = available.Count(e => e.Category.Stub == topics[0].Category.Stub) == chosen.Count;
            return (name, whole ? $"Guernsey data: all {chosen.Count} datasets on {name.ToLower(Gb)}" : $"Guernsey data: {chosen.Count} datasets on {name.ToLower(Gb)}");
        }

        return ("Guernsey in data", $"{chosen.Count} datasets across {topics.Count} topics");
    }

    // ---------- charts ----------

    /// <summary>
    /// Cuts a dated chart down to the chosen years and drops empty periods at either end, as the site
    /// does. False when nothing is left to draw. Charts of categories show their latest snapshot and are left alone.
    /// </summary>
    private static bool InPeriod(ChartSpec spec, ReportRequest request)
    {
        if (spec.XType != "datetime") return spec.Series.Any(s => s.Data.Any(d => d != null));

        long from = long.MaxValue, to = long.MinValue;
        var kept = new List<List<object>>();

        foreach (var series in spec.Series)
        {
            var points = series.Data.OfType<object[]>().Where(p =>
            {
                var year = DateTimeOffset.FromUnixTimeMilliseconds(Convert.ToInt64(p[0])).Year;
                return (request.From == null || year >= request.From) && (request.To == null || year <= request.To);
            }).ToList();

            foreach (var point in points.Where(p => p[1] != null))
            {
                var x = Convert.ToInt64(point[0]);
                from = Math.Min(from, x);
                to = Math.Max(to, x);
            }

            kept.Add(points.Cast<object>().ToList());
        }

        if (from > to) return false;

        for (var i = 0; i < spec.Series.Count; i++)
        {
            spec.Series[i] = new ChartSeries
            {
                Name = spec.Series[i].Name,
                Data = kept[i].Where(p => Convert.ToInt64(((object[])p)[0]) is var x && x >= from && x <= to).ToList()
            };
        }

        return true;
    }

    private static double SvgHeight(string svg)
    {
        var match = SvgHeightAttribute().Match(svg);
        return match.Success ? double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) : 200;
    }

    // ---------- tables ----------

    private static ReportTable Table(string json, ReportRequest request)
    {
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Array) return null;

        var rows = document.RootElement.EnumerateArray().Where(r => r.ValueKind == JsonValueKind.Object).ToList();
        if (rows.Count == 0) return null;

        // columns in the order they first appear, since later rows can add some
        var columns = new List<string>();
        var seen = new HashSet<string>();
        foreach (var property in rows.SelectMany(r => r.EnumerateObject()))
        {
            if (seen.Add(property.Name)) columns.Add(property.Name);
        }

        var period = PeriodColumn(columns, rows);
        var all = rows.Count;

        if (request.HasPeriod && period != null)
        {
            rows = rows.Where(r =>
            {
                var year = r.TryGetProperty(period, out var value) ? YearOf(value) : null;
                return year == null || ((request.From == null || year >= request.From) && (request.To == null || year <= request.To));
            }).ToList();
        }

        var numeric = columns.Select(c => rows.Count > 0 && rows.All(r =>
            !r.TryGetProperty(c, out var v) || v.ValueKind is JsonValueKind.Number or JsonValueKind.Null)).ToArray();

        // a year is a label, not a quantity, so it gets no thousands separator
        var plain = columns.Select(c => c == period || c.Contains("year", StringComparison.OrdinalIgnoreCase)).ToArray();

        var cells = rows.Select(r => columns.Select((c, i) => r.TryGetProperty(c, out var v) ? Cell(v, plain[i]) : string.Empty).ToArray()).ToList();

        return new ReportTable(columns.ToArray(), numeric, cells, all, columns[0] == period || !numeric[0]);
    }

    /// <summary>The column that says when each row is for, if nearly every row has a year in it.</summary>
    private static string PeriodColumn(List<string> columns, List<JsonElement> rows)
    {
        foreach (var column in columns.Where(c => PeriodName().IsMatch(c)))
        {
            var dated = rows.Count(r => r.TryGetProperty(column, out var value) && YearOf(value) != null);
            if (dated >= rows.Count * 0.8) return column;
        }

        return null;
    }

    private static int? YearOf(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Number)
        {
            return value.TryGetInt32(out var number) && number is >= 1800 and <= 2200 ? number : null;
        }

        if (value.ValueKind != JsonValueKind.String) return null;

        var match = YearInText().Match(value.GetString() ?? string.Empty);
        return match.Success ? int.Parse(match.Value, CultureInfo.InvariantCulture) : null;
    }

    private static string Cell(JsonElement value, bool plain)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Null or JsonValueKind.Undefined:
                return string.Empty;
            case JsonValueKind.True:
                return "Yes";
            case JsonValueKind.False:
                return "No";
            case JsonValueKind.Number:
                if (plain && value.TryGetInt64(out var whole)) return whole.ToString(CultureInfo.InvariantCulture);
                return value.GetDouble().ToString("#,0.####", Gb);
            case JsonValueKind.String:
                var text = (value.GetString() ?? string.Empty).Trim();
                // "2020-03-31T00:00:00" is a date with no time worth showing
                return text.EndsWith("T00:00:00", StringComparison.Ordinal) ? text[..^9] : text;
            default:
                return value.GetRawText();
        }
    }

    [GeneratedRegex("height=\"([0-9.]+)\"")]
    private static partial Regex SvgHeightAttribute();

    [GeneratedRegex("year|date|quarter|period|month", RegexOptions.IgnoreCase)]
    private static partial Regex PeriodName();

    [GeneratedRegex(@"(?<!\d)(1[89]\d\d|2[01]\d\d)(?!\d)")]
    private static partial Regex YearInText();
}
