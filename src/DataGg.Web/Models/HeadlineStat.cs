using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DataGg.Core.Types;

namespace DataGg.Web.Models;

/// <summary>A headline figure for the home page: latest value, change, and a short trend.</summary>
public class HeadlineStat
{
    public string Label { get; init; }
    public string Value { get; init; }

    /// <summary>The period the value is for, e.g. "Mar 2024" or "Q2 2024".</summary>
    public string Period { get; init; }

    /// <summary>Signed change text, e.g. "+4.2%". Null when there is nothing to compare with.</summary>
    public string Delta { get; init; }

    /// <summary>What the change is measured against, e.g. "vs Mar 2023".</summary>
    public string DeltaBasis { get; init; }

    public string Url { get; init; }

    /// <summary>Recent values, oldest first, for the sparkline.</summary>
    public IReadOnlyList<double> Trend { get; init; } = [];

    /// <summary>Sparkline points in a 100 x 30 box, as an SVG "points" string.</summary>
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

    public string SparklineLastY()
    {
        var last = SparklinePoints()?.Split(' ').LastOrDefault();
        return last?.Split(',')[1];
    }
}

public static class HeadlineStats
{
    private static readonly CultureInfo Gb = CultureInfo.GetCultureInfo("en-GB");

    /// <summary>
    /// Builds the headline figures from the cached data. A dataset that is missing or
    /// malformed is skipped rather than breaking the page.
    /// </summary>
    public static List<HeadlineStat> Build(DataCache data)
    {
        var stats = new List<HeadlineStat>();

        foreach (var build in new Func<DataCache, HeadlineStat>[]
                 { Inflation, HousePrice, Employment, Buses, Vehicles, Prison })
        {
            try
            {
                var stat = build(data);
                if (stat != null) stats.Add(stat);
            }
            catch (Exception ex)
            {
                Serilog.Log.Warning(ex, "Could not build headline stat {Stat}", build.Method.Name);
            }
        }

        return stats;
    }

    private static HeadlineStat Inflation(DataCache data)
    {
        var rows = data.InflationChanges
            .Where(r => r.RpixAnnualChange.HasValue)
            .OrderBy(r => r.Date)
            .ToList();
        if (rows.Count == 0) return null;

        var latest = rows[^1];
        var previous = rows.Count > 1 ? rows[^2] : null;

        return new HeadlineStat
        {
            Label = "RPIX inflation, annual",
            Value = $"{latest.RpixAnnualChange.Value.ToString("0.0", Gb)}%",
            Period = QuarterName(latest.Date),
            Delta = previous == null ? null : SignedPoints(latest.RpixAnnualChange.Value - previous.RpixAnnualChange.Value),
            DeltaBasis = previous == null ? null : $"vs {QuarterName(previous.Date)}",
            Url = "/Charts/Inflation",
            Trend = Tail(rows.Select(r => r.RpixAnnualChange.Value), 20)
        };
    }

    private static HeadlineStat HousePrice(DataCache data)
    {
        var rows = data.HouseLocalPrices
            .Where(r => r.Mean > 0)
            .OrderBy(r => r.Year).ThenBy(r => r.Quarter, StringComparer.Ordinal)
            .ToList();
        if (rows.Count == 0) return null;

        var latest = rows[^1];
        var yearAgo = rows.LastOrDefault(r => r.Year == latest.Year - 1 && r.Quarter == latest.Quarter);

        return new HeadlineStat
        {
            Label = "Average local market house price",
            Value = "£" + latest.Mean.ToString("N0", Gb),
            Period = $"{latest.Quarter} {latest.Year}",
            Delta = yearAgo == null ? null : SignedPercent(latest.Mean, yearAgo.Mean),
            DeltaBasis = yearAgo == null ? null : $"vs {yearAgo.Quarter} {yearAgo.Year}",
            Url = "/Charts/Housing",
            Trend = Tail(rows.Select(r => r.Mean), 20)
        };
    }

    private static HeadlineStat Employment(DataCache data)
    {
        var rows = data.EmploymentTotals
            .Where(r => r.TotalInEmployment.HasValue)
            .Select(r => (Date: DateTime.Parse(r.DateTaken, Gb), Value: (double)r.TotalInEmployment.Value))
            .OrderBy(r => r.Date)
            .ToList();
        if (rows.Count == 0) return null;

        var latest = rows[^1];
        var yearAgo = rows.Where(r => r.Date == latest.Date.AddYears(-1)).Select(r => (double?)r.Value).FirstOrDefault();

        return new HeadlineStat
        {
            Label = "People in employment",
            Value = latest.Value.ToString("N0", Gb),
            Period = latest.Date.ToString("MMM yyyy", Gb),
            Delta = yearAgo == null ? null : SignedPercent(latest.Value, yearAgo.Value),
            DeltaBasis = yearAgo == null ? null : $"vs {latest.Date.AddYears(-1).ToString("MMM yyyy", Gb)}",
            Url = "/Charts/Employment",
            Trend = Tail(rows.Select(r => r.Value), 20)
        };
    }

    private static HeadlineStat Buses(DataCache data)
    {
        var months = new List<(DateTime Month, double Value)>();

        foreach (var year in data.BusUsage.OrderBy(y => y.Year))
        {
            var values = new[]
            {
                year.January, year.February, year.March, year.April, year.May, year.June,
                year.July, year.August, year.September, year.October, year.November, year.December
            };

            for (var m = 0; m < values.Length; m++)
            {
                if (values[m].HasValue)
                {
                    months.Add((new DateTime((int)year.Year, m + 1, 1), values[m].Value));
                }
            }
        }

        if (months.Count == 0) return null;

        var latest = months[^1];
        var yearAgo = months.Where(m => m.Month == latest.Month.AddYears(-1)).Select(m => (double?)m.Value).FirstOrDefault();

        return new HeadlineStat
        {
            Label = "Bus passengers in the month",
            Value = latest.Value.ToString("N0", Gb),
            Period = latest.Month.ToString("MMM yyyy", Gb),
            Delta = yearAgo == null ? null : SignedPercent(latest.Value, yearAgo.Value),
            DeltaBasis = yearAgo == null ? null : $"vs {latest.Month.AddYears(-1).ToString("MMM yyyy", Gb)}",
            Url = "/Charts/Buses",
            Trend = Tail(months.Select(m => m.Value), 24)
        };
    }

    private static HeadlineStat Vehicles(DataCache data)
    {
        var rows = data.TransportRegisteredVehicles
            .OrderBy(r => r.Year)
            // Motorcycles are left out: from 2018 the source's motorcycle column repeats the
            // private + commercial total, which would double the figure.
            .Select(r => (r.Year, Value: (double)(r.MotorVehiclesPrivate + r.MotorVehiclesCommercial)))
            .ToList();

        return Yearly(rows, "Cars and commercial vehicles", "/Charts/Transport");
    }

    private static HeadlineStat Prison(DataCache data)
    {
        var rows = data.CrimePrisonPopulation
            .OrderBy(r => r.Year)
            .Select(r => (r.Year, Value: (double)r.NumberOfPrisoners))
            .ToList();

        return Yearly(rows, "Prison population", "/Charts/Crime");
    }

    private static HeadlineStat Yearly(List<(long Year, double Value)> rows, string label, string url)
    {
        if (rows.Count == 0) return null;

        var latest = rows[^1];
        var previous = rows.Count > 1 ? rows[^2] : ((long Year, double Value)?)null;

        return new HeadlineStat
        {
            Label = label,
            Value = latest.Value.ToString("N0", Gb),
            Period = latest.Year.ToString(CultureInfo.InvariantCulture),
            Delta = previous == null ? null : SignedPercent(latest.Value, previous.Value.Value),
            DeltaBasis = previous == null ? null : $"vs {previous.Value.Year}",
            Url = url,
            Trend = Tail(rows.Select(r => r.Value), 20)
        };
    }

    private static List<double> Tail(IEnumerable<double> values, int count)
    {
        var list = values.ToList();
        return list.Skip(Math.Max(0, list.Count - count)).ToList();
    }

    private static string QuarterName(DateTime date) => $"Q{(date.Month - 1) / 3 + 1} {date.Year}";

    private static string SignedPercent(double now, double before)
    {
        if (before == 0) return null;
        var change = (now - before) / before * 100;
        return (change >= 0 ? "+" : "−") + Math.Abs(change).ToString("0.0", Gb) + "%";
    }

    private static string SignedPoints(double change) =>
        (change >= 0 ? "+" : "−") + Math.Abs(change).ToString("0.0", Gb) + " pts";
}
