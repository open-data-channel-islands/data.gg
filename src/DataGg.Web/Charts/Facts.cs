using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DataGg.Core.Types;

namespace DataGg.Web.Charts;

public enum FactMode
{
    /// <summary>Compare the figure at the end of the range with the figure at the start.</summary>
    Point,

    /// <summary>Monthly or quarterly counts: add up each complete calendar year and compare the years.</summary>
    YearTotal
}

/// <summary>
/// One figure on the Facts page. It is read from a chart in the <see cref="ChartCatalog"/> so the two
/// can never disagree. <paramref name="Series"/> names the chart series to use; null adds all of them up.
/// <paramref name="Signed"/> marks a figure that can be negative, where a percentage change means nothing.
/// </summary>
public record FactMeasure(string Topic, string Label, string Chart, string Series = null,
    FactMode Mode = FactMode.Point, bool Signed = false);

/// <summary>The period the Facts page compares across.</summary>
public class FactRange
{
    /// <summary>Look this many years back from each figure's own latest data. Null with no From/To means all of it.</summary>
    public int? Years { get; init; }

    /// <summary>A fixed span of calendar years, used instead of <see cref="Years"/> when either is set.</summary>
    public int? From { get; init; }
    public int? To { get; init; }

    public bool IsCustom => From != null || To != null;

    public string Describe() =>
        IsCustom ? $"{From?.ToString(CultureInfo.InvariantCulture) ?? "the start"} to {To?.ToString(CultureInfo.InvariantCulture) ?? "the latest data"}"
        : Years == null ? "all available data"
        : Years == 1 ? "the last year of data"
        : $"the last {Years} years of data";
}

public class Fact
{
    public string Topic { get; init; }
    public string Label { get; init; }
    public string Url { get; init; }

    public string StartPeriod { get; init; }
    public string EndPeriod { get; init; }
    public string StartValue { get; init; }
    public string EndValue { get; init; }

    /// <summary>Signed change in the figure's own units, e.g. "+£186,244" or "−1.2 pts".</summary>
    public string Change { get; init; }

    /// <summary>Signed percentage change, or null where a percentage would mislead (rates, signed figures).</summary>
    public string PercentText { get; init; }
    public double? Percent { get; init; }

    public double RawChange { get; init; }
    public bool IsRate { get; init; }

    /// <summary>How far the comparison actually spans, in years.</summary>
    public double SpanYears { get; init; }

    public bool BigRise { get; init; }
    public bool BigFall { get; init; }
    public bool RecordHigh { get; init; }
    public bool RecordLow { get; init; }

    /// <summary>The figure's data stops so far short of today that it is kept out of the highlights.</summary>
    public bool Stale { get; init; }

    /// <summary>The figure's latest data is not from this year or last, which is worth pointing out.</summary>
    public bool Dated { get; init; }

    /// <summary>The data does not go back as far as the range asked for.</summary>
    public bool Shortened { get; init; }

    public IReadOnlyList<double> Trend { get; init; } = [];

    /// <summary>How much a big rise or fall is ranked by: percent, or points for a rate.</summary>
    public double Magnitude => Math.Abs(Percent ?? RawChange);

    public string SparklinePoints()
    {
        if (Trend.Count < 2) return null;

        var min = Trend.Min();
        var range = Trend.Max() - min;
        var step = 100d / (Trend.Count - 1);

        return string.Join(" ", Trend.Select((v, i) =>
        {
            var y = range == 0 ? 15 : 28 - (v - min) / range * 26;
            return string.Create(CultureInfo.InvariantCulture, $"{i * step:0.##},{y:0.##}");
        }));
    }
}

public static class Facts
{
    private static readonly CultureInfo Gb = CultureInfo.GetCultureInfo("en-GB");

    /// <summary>A figure whose latest data is more than this many years behind is left out of the highlights.</summary>
    public const int StaleAfterYears = 5;

    /// <summary>Counts this small swing by large percentages on tiny changes, so they are never flagged.</summary>
    private const double SmallCount = 20;

    /// <summary>The figures on the page, in the order they are shown.</summary>
    public static readonly FactMeasure[] Measures =
    [
        new("Prices and earnings", "RPIX inflation, annual", "inflation-annual", "RPIX"),
        new("Prices and earnings", "Retail prices (RPI index)", "inflation-index", "RPI index"),
        new("Prices and earnings", "Earnings, male", "earnings-sex", "Male"),
        new("Prices and earnings", "Earnings, female", "earnings-sex", "Female"),

        new("Housing", "Mean local market house price", "housing-mean-price", "Mean price"),
        new("Housing", "Median local market house price", "housing-median-prices", "Local market"),
        new("Housing", "Median open market house price", "housing-median-prices", "Open market"),
        new("Housing", "Local market sales in the year", "housing-transactions", "Transactions", FactMode.YearTotal),
        new("Housing", "Homes created in the year", "housing-supply", "Created"),
        new("Housing", "Homes with planning permission", "housing-pipeline", "With permission, not yet finished"),

        new("Work and finance", "People in employment", "employment-totals", "In employment"),
        new("Work and finance", "Self-employed", "employment-totals", "Self-employed"),
        new("Work and finance", "Registered unemployed", "employment-totals", "Registered unemployed"),
        new("Work and finance", "Bank deposits", "finance-deposits", "Total deposits"),
        new("Work and finance", "Licensed banks", "finance-licences", "Banking licences"),
        new("Work and finance", "Income tax from individuals (£m)", "economy-tax-income", "Income tax, individuals"),
        new("Work and finance", "People receiving a States pension", "benefits-pension"),
        new("Work and finance", "Guernsey Insurance Fund (£m)", "benefits-insurance-fund"),

        new("Population", "Population", "population-age-bands"),
        new("Population", "People aged 65 and over", "population-age-bands", "65 and over"),
        new("Population", "Births in the year", "population-natural-change", "Births", FactMode.YearTotal),
        new("Population", "Deaths in the year", "population-natural-change", "Deaths", FactMode.YearTotal),
        new("Population", "Net migration in the year", "population-migration", "Net migration", FactMode.YearTotal, Signed: true),

        new("Getting around", "Bus passengers in the year", "bus-usage", "Passengers", FactMode.YearTotal),
        new("Getting around", "Private motor vehicles", "registered-vehicles", "Private motor vehicles"),
        new("Getting around", "Commercial motor vehicles", "registered-vehicles", "Commercial motor vehicles"),
        new("Getting around", "Staying visitors in the year", "tourism-visitors", "Staying visitors", FactMode.YearTotal),
        new("Getting around", "Visitor accommodation capacity (people)", "tourism-accommodation-capacity"),
        new("Getting around", "Air passengers in the year", "tourism-air-vs-sea", "Air", FactMode.YearTotal),
        new("Getting around", "Sea passengers in the year", "tourism-air-vs-sea", "Sea", FactMode.YearTotal),
        new("Getting around", "Road collisions", "traffic-collisions", "Collisions"),

        new("Crime and safety", "Crimes reported", "crime-totals", "Reported"),
        new("Crime and safety", "Prison population", "prison-population", "Prisoners"),
        new("Crime and safety", "Fire and rescue attendances", "fire-attendances"),

        new("Energy and environment", "Greenhouse gas emissions (kt CO₂e)", "emission-types"),
        new("Energy and environment", "Electricity imported (MWh)", "energy-imported-vs-generated", "Imported"),
        new("Energy and environment", "Electricity generated on island (MWh)", "energy-imported-vs-generated", "Generated on island"),
        new("Energy and environment", "Household waste recycled (thousand tonnes)", "waste-household", "Recycled"),
        new("Energy and environment", "Water pollution incidents", "water-pollution", "Incidents"),

        new("Education and aid", "GCSE Attainment 8, Bailiwick", "education-gcse-attainment", "Bailiwick"),
        new("Education and aid", "Students in UK higher education", "education-students-in-uk"),
        new("Education and aid", "Overseas aid and emergency relief", "overseas-aid")
    ];

    /// <summary>The percentage change that counts as a big jump or loss over a span of this many years.</summary>
    public static double BigChangePercent(double spanYears) => Math.Clamp(10 + 4 * (spanYears - 1), 10, 50);

    /// <summary>The change, in percentage points, that counts as big for a figure that is itself a rate.</summary>
    public const double BigChangePoints = 2;

    /// <summary>
    /// Works out every figure for the range. A figure whose data is missing, malformed or has
    /// nothing in the range is left out rather than breaking the page.
    /// </summary>
    public static List<Fact> Build(DataCache data, FactRange range, DateTime today)
    {
        var facts = new List<Fact>();

        foreach (var measure in Measures)
        {
            try
            {
                var fact = BuildOne(measure, data, range, today);
                if (fact != null) facts.Add(fact);
            }
            catch (Exception ex)
            {
                Serilog.Log.Warning(ex, "Could not build fact {Fact}", measure.Label);
            }
        }

        return facts;
    }

    /// <summary>The earliest and latest years any figure has data for, to fill the year pickers.</summary>
    public static (int First, int Last) YearSpan(DataCache data)
    {
        int first = int.MaxValue, last = int.MinValue;

        foreach (var chart in Measures.Select(m => m.Chart).Distinct())
        {
            try
            {
                foreach (var point in ChartCatalog.Build(chart, data).Series.SelectMany(Points))
                {
                    first = Math.Min(first, point.Date.Year);
                    last = Math.Max(last, point.Date.Year);
                }
            }
            catch (Exception)
            {
                // the figure itself is skipped in Build
            }
        }

        return first > last ? (2000, DateTime.UtcNow.Year) : (first, last);
    }

    private readonly record struct Point(DateTime Date, double Value);

    private static Fact BuildOne(FactMeasure measure, DataCache data, FactRange range, DateTime today)
    {
        var spec = ChartCatalog.Build(measure.Chart, data);
        if (spec.XType != "datetime") return null;

        var chosen = measure.Series == null
            ? spec.Series
            : spec.Series.Where(s => s.Name == measure.Series).ToList();
        if (chosen.Count == 0) return null;

        // one value per date, adding the series together when the figure is a total
        var all = chosen.SelectMany(Points)
            .GroupBy(p => p.Date)
            .Select(g => new Point(g.Key, g.Sum(p => p.Value)))
            .OrderBy(p => p.Date)
            .ToList();

        var format = spec.XFormat;

        if (measure.Mode == FactMode.YearTotal)
        {
            var perYear = format == "month" ? 12 : format == "quarter" ? 4 : 1;
            all = all.GroupBy(p => p.Date.Year)
                .Where(g => g.Count() == perYear)
                .Select(g => new Point(new DateTime(g.Key, 1, 1), g.Sum(p => p.Value)))
                .OrderBy(p => p.Date)
                .ToList();
            format = "year";
        }

        if (all.Count < 2) return null;

        Point start, end;
        var shortened = false;

        if (range.IsCustom)
        {
            var inRange = all.Where(p => (range.From == null || p.Date.Year >= range.From)
                                         && (range.To == null || p.Date.Year <= range.To)).ToList();
            if (inRange.Count < 2) return null;
            start = inRange[0];
            end = inRange[^1];
        }
        else
        {
            end = all[^1];

            if (range.Years == null)
            {
                start = all[0];
            }
            else
            {
                var target = end.Date.AddYears(-range.Years.Value);
                start = all.Where(p => p.Date < end.Date)
                    .OrderBy(p => Math.Abs((p.Date - target).TotalDays))
                    .First();

                // the nearest point is well after the target: the data simply starts later
                shortened = (start.Date - target).TotalDays > 200;
            }
        }

        if (start.Date >= end.Date) return null;

        var isRate = spec.Suffix == "%";
        var change = end.Value - start.Value;
        double? percent = isRate || measure.Signed || start.Value == 0
            ? null
            : change / Math.Abs(start.Value) * 100;

        var spanYears = (end.Date - start.Date).TotalDays / 365.25;
        var stale = end.Date.Year < today.Year - StaleAfterYears;
        var dated = end.Date.Year < today.Year - 1;

        // only whole-number counts: 13.6 thousand tonnes is not a small number
        var small = !isRate && spec.Decimals == 0
                    && Math.Max(Math.Abs(start.Value), Math.Abs(end.Value)) < SmallCount;
        var big = isRate
            ? Math.Abs(change) >= BigChangePoints
            : percent != null && !small && Math.Abs(percent.Value) >= BigChangePercent(spanYears);

        // a record only means something against the whole history, not just the chosen range
        var record = all.Count >= 5 && end.Date == all[^1].Date;

        var trend = all.Where(p => p.Date >= start.Date && p.Date <= end.Date).Select(p => p.Value).ToList();

        var page = ChartPages.Locate(measure.Chart);

        return new Fact
        {
            Topic = measure.Topic,
            Label = measure.Label,
            Url = page == null ? null : $"/Charts/{page.Value.Stub}#{page.Value.SectionId}",
            StartPeriod = Period(start.Date, format),
            EndPeriod = Period(end.Date, format),
            StartValue = Value(start.Value, spec),
            EndValue = Value(end.Value, spec),
            Change = isRate
                ? Signed(change, Math.Max(1, spec.Decimals)) + " pts"
                : Sign(change) + Value(Math.Abs(change), spec),
            Percent = percent,
            PercentText = percent == null ? null : Signed(percent.Value, Math.Abs(percent.Value) < 10 ? 1 : 0) + "%",
            RawChange = change,
            IsRate = isRate,
            SpanYears = spanYears,
            BigRise = big && change > 0,
            BigFall = big && change < 0,
            RecordHigh = record && end.Value >= all.Max(p => p.Value) && all.Count(p => p.Value == end.Value) == 1,
            RecordLow = record && end.Value <= all.Min(p => p.Value) && all.Count(p => p.Value == end.Value) == 1,
            Stale = stale,
            Dated = dated,
            Shortened = shortened,
            Trend = Thin(trend, 60)
        };
    }

    private static IEnumerable<Point> Points(ChartSeries series)
    {
        foreach (var item in series.Data)
        {
            if (item is not object[] { Length: 2 } pair || pair[1] == null) continue;

            var date = DateTimeOffset.FromUnixTimeMilliseconds(Convert.ToInt64(pair[0], CultureInfo.InvariantCulture)).UtcDateTime;
            var value = Convert.ToDouble(pair[1], CultureInfo.InvariantCulture);
            if (!double.IsNaN(value)) yield return new Point(date, value);
        }
    }

    private static string Period(DateTime date, string format) => format switch
    {
        "month" => date.ToString("MMM yyyy", Gb),
        "quarter" => $"Q{(date.Month - 1) / 3 + 1} {date.Year}",
        _ => date.Year.ToString(CultureInfo.InvariantCulture)
    };

    private static string Value(double value, ChartSpec spec)
    {
        var number = Math.Abs(value).ToString("N" + spec.Decimals, Gb);
        return (value < 0 ? "−" : "") + spec.Prefix + number + spec.Suffix;
    }

    private static string Sign(double value) => value > 0 ? "+" : value < 0 ? "−" : "";

    private static string Signed(double value, int decimals) =>
        Sign(value) + Math.Abs(value).ToString("N" + decimals, Gb);

    /// <summary>Keeps a sparkline to a sensible number of points, always including the last.</summary>
    private static List<double> Thin(List<double> values, int max)
    {
        if (values.Count <= max) return values;

        var step = (values.Count - 1d) / (max - 1);
        return Enumerable.Range(0, max).Select(i => values[(int)Math.Round(i * step)]).ToList();
    }
}
