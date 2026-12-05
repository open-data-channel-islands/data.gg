using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DataGg.Core.Types;

namespace DataGg.Web.Charts;

/// <summary>
/// A figure the quiz can ask about. It is read from a chart in the <see cref="ChartCatalog"/>, so the
/// answers always match the charts. <paramref name="Series"/> names the chart series; null adds them all up.
/// </summary>
/// <param name="Subject">How the figure reads mid-sentence, e.g. "the average sea temperature".</param>
/// <param name="More">For children: what a year can have more of, e.g. "more foggy days".</param>
/// <param name="YearTotal">Monthly or quarterly counts are added up into whole calendar years.</param>
/// <param name="Gap">How far apart two values must be, as a share, before they are set against each other.</param>
/// <param name="Step">Spaces the choices for a guess by this amount instead of by half as much again.</param>
/// <param name="Unit">Written after a value where the chart itself has no suffix.</param>
/// <param name="Ask">Replaces the wording of the guess-the-figure question; {0} is the period.</param>
/// <param name="PartialLast">The latest year is not complete, so it is left out.</param>
public record QuizMeasure(string Chart, string Series, string Subject, string More = null,
    bool Kids = false, bool Adults = false, bool YearTotal = false, double Gap = 0.1, double Step = 0,
    string Unit = null, string Ask = null, bool PartialLast = false);

/// <summary>A chart whose series are set against each other: which was the biggest in the latest year?</summary>
/// <param name="Ask">The question; {0} is the year.</param>
public record QuizContest(string Chart, string Ask, bool Kids = false, string Unit = null, params string[] Exclude);

public class QuizQuestion
{
    /// <summary>"kids" or "adults".</summary>
    public string Level { get; init; }

    /// <summary>The figure asked about. A round never asks about the same one twice.</summary>
    public string Key { get; init; }

    public string Text { get; init; }
    public List<string> Options { get; init; }

    /// <summary>Index of the right answer in <see cref="Options"/>.</summary>
    public int Answer { get; init; }

    /// <summary>The real figures, shown once the question has been answered.</summary>
    public string Explain { get; init; }

    /// <summary>The chart the answer comes from.</summary>
    public string Url { get; init; }
}

public static class Quiz
{
    public const string Kids = "kids";
    public const string Adults = "adults";

    private static readonly CultureInfo Gb = CultureInfo.GetCultureInfo("en-GB");

    public static readonly QuizMeasure[] Measures =
    [
        new("bus-usage", "Passengers", "the number of bus journeys in a year", "more bus journeys", Kids: true, Adults: true, YearTotal: true),
        new("weather-sea-temperature", "Average", "the average sea temperature", "a warmer sea", Kids: true, Adults: true, Gap: 0.04, Step: 2),
        new("weather-fog", "Days with fog", "the number of foggy days at the airport", "more foggy days at the airport", Kids: true, Adults: true),
        new("weather-rainfall", "Rainfall", "the rainfall in a year", "more rain", Kids: true, YearTotal: true),
        new("weather-sunshine", "Sunshine", "the amount of sunshine in a year", "more sunshine", Kids: true, YearTotal: true, Gap: 0.05),
        new("environment-asian-hornets", "Queens captured", "the number of Asian hornet queens caught", "more Asian hornet queens caught", Kids: true, PartialLast: true),
        new("environment-cattle", null, "the number of cattle", "more cattle", Kids: true, Adults: true, Gap: 0.05),
        new("transport-electric-vehicles", "Electric vehicles", "the number of electric vehicles", "more electric vehicles", Kids: true, Adults: true),
        new("registered-vehicles", null, "the number of vehicles registered", "more vehicles", Kids: true, Gap: 0.05),
        new("population-age-bands", null, "the population of Guernsey", "more people living in Guernsey", Kids: true, Adults: true, Gap: 0.02),
        new("fishing-catches", null, "the weight of fish and shellfish landed", "more fish and shellfish landed", Kids: true, Adults: true, Unit: " tonnes"),
        new("tourism-cruises", "Cruise passengers", "the number of cruise ship passengers in a year", "more cruise ship passengers", Kids: true, Adults: true, YearTotal: true),
        new("waste-household", "Recycled", "the amount of household waste recycled", "more household waste recycled", Kids: true, Unit: " thousand tonnes"),
        new("traffic-collisions", "Collisions", "the number of road collisions", "more road collisions", Kids: true, Adults: true),
        new("population-natural-change", "Births", "the number of babies born in a year", "more babies born", Kids: true, Adults: true, YearTotal: true),

        new("housing-mean-price", "Mean price", "the average local market house price", Adults: true),
        new("housing-median-prices", "Open market", "the median open market house price", Adults: true),
        new("housing-rents", "Average monthly rent", "the average monthly rent for a local market home", Adults: true),
        new("housing-affordability", "Price to earnings ratio", "the ratio of house prices to earnings", Adults: true, Step: 4, Unit: " years",
            Ask: "Roughly how many years of median earnings did the average local market home cost in {0}?"),
        new("economy-gdp", "Nominal GDP", "Guernsey's GDP", Adults: true),
        new("economy-gdp-per-capita", "Real GDP per person (2023 prices)", "real GDP per person", Adults: true),
        new("economy-companies", "Companies", "the number of companies on the Guernsey Registry", Adults: true),
        new("economy-freight", "Imports", "the weight of freight imported", Adults: true, Unit: " tonnes"),
        new("population-age-bands", "65 and over", "the number of people aged 65 and over", Adults: true),
        new("inflation-annual", "RPIX", "the annual rate of RPIX inflation", Adults: true, Step: 2),
        new("finance-deposits", "Total deposits", "the total held in Guernsey bank deposits", Adults: true),
        new("crime-totals", "Reported", "the number of crimes reported", Adults: true),
        new("prison-population", "Prisoners", "the prison population", Adults: true),
        new("crime-domestic-abuse", "Referred to police", "the number of domestic abuse cases referred to the police", Adults: true),
        new("employment-totals", "In employment", "the number of people in employment", Adults: true, Gap: 0.05),
        new("registered-vehicles", "Private motor vehicles", "the number of private motor vehicles registered", Adults: true, Gap: 0.05)
    ];

    public static readonly QuizContest[] Contests =
    [
        new("fishing-catches", "Which did Guernsey's fishing boats land the most of in {0}?", Kids: true, Unit: " tonnes"),
        new("transport-electric-vehicles", "Which were there most of in Guernsey at the end of {0}?", Kids: true),
        new("housing-types", "Which type of home was most common in Guernsey in {0}?", Kids: true, Exclude: ["Other"]),
        new("housing-bedrooms", "How many bedrooms did the most Guernsey homes have in {0}?", Exclude: ["Unknown"]),
        new("emission-sources", "Which produced the most greenhouse gas in Guernsey in {0}?", Unit: " thousand tonnes", Exclude: ["Other"]),
        new("overseas-aid", "Which region received the most Guernsey overseas aid in {0}?")
    ];

    /// <summary>
    /// Every question that can be asked of the current data. A figure whose data is missing or
    /// malformed is skipped, and a question is only asked where the answer is clear-cut.
    /// </summary>
    public static List<QuizQuestion> Build(DataCache data, Random random)
    {
        var questions = new List<QuizQuestion>();

        foreach (var measure in Measures)
        {
            try
            {
                questions.AddRange(ForMeasure(measure, data, random));
            }
            catch (Exception ex)
            {
                Serilog.Log.Warning(ex, "Could not build quiz questions for {Chart}", measure.Chart);
            }
        }

        foreach (var contest in Contests)
        {
            try
            {
                questions.AddRange(ForContest(contest, data, random));
            }
            catch (Exception ex)
            {
                Serilog.Log.Warning(ex, "Could not build quiz questions for {Chart}", contest.Chart);
            }
        }

        return questions;
    }

    /// <summary>One children's question that stays the same all day, for the home page.</summary>
    public static QuizQuestion OfTheDay(DataCache data, DateTime today)
    {
        var seed = today.Year * 10000 + today.Month * 100 + today.Day;
        var pool = Build(data, new Random(seed)).Where(q => q.Level == Kids).ToList();
        return pool.Count == 0 ? null : pool[new Random(seed).Next(pool.Count)];
    }

    private readonly record struct Point(DateTime Date, double Value);

    private static IEnumerable<QuizQuestion> ForMeasure(QuizMeasure measure, DataCache data, Random random)
    {
        var spec = ChartCatalog.Build(measure.Chart, data);
        if (spec.XType != "datetime") yield break;

        var chosen = measure.Series == null ? spec.Series : spec.Series.Where(s => s.Name == measure.Series).ToList();
        if (chosen.Count == 0) yield break;

        // one value per date; a total only counts where every series has a figure
        var points = chosen.SelectMany(Points)
            .GroupBy(p => p.Date)
            .Where(g => g.Count() == chosen.Count)
            .Select(g => new Point(g.Key, g.Sum(p => p.Value)))
            .OrderBy(p => p.Date)
            .ToList();

        var format = spec.XFormat;

        if (measure.YearTotal)
        {
            var perYear = format == "month" ? 12 : format == "quarter" ? 4 : 1;
            points = points.GroupBy(p => p.Date.Year)
                .Where(g => g.Count() == perYear)
                .Select(g => new Point(new DateTime(g.Key, 1, 1), g.Sum(p => p.Value)))
                .OrderBy(p => p.Date)
                .ToList();
            format = "year";
        }

        if (measure.PartialLast && points.Count > 0) points.RemoveAt(points.Count - 1);
        if (points.Count < 2) yield break;

        var page = ChartPages.Locate(measure.Chart);
        var url = page == null ? null : $"/Charts/{page.Value.Stub}#{page.Value.SectionId}";
        var key = measure.Chart + "|" + measure.Series;
        var latest = points[^1];

        string Show(double value) => Exact(value, spec, measure.Unit);
        string When(Point point) => Period(point.Date, format);

        // an earlier point, the same time of year, far enough from the latest to be a fair comparison
        Point? Earlier()
        {
            var candidates = points
                .Where(p => p.Date.Month == latest.Date.Month && latest.Date.Year - p.Date.Year >= 4)
                .Where(p => Apart(p.Value, latest.Value, measure.Gap))
                .ToList();
            return candidates.Count == 0 ? null : candidates[random.Next(candidates.Count)];
        }

        if (measure.Kids)
        {
            if (Earlier() is { } then)
            {
                yield return new QuizQuestion
                {
                    Level = Kids,
                    Key = key,
                    Text = measure.More != null && format == "year"
                        ? $"Which year had {measure.More}: {When(then)} or {When(latest)}?"
                        : $"When was {measure.Subject} higher: in {When(then)} or in {When(latest)}?",
                    Options = [When(then), When(latest)],
                    Answer = latest.Value > then.Value ? 1 : 0,
                    Explain = $"{Capital(measure.Subject)} was {Show(then.Value)} in {When(then)} and {Show(latest.Value)} in {When(latest)}.",
                    Url = url
                };
            }

            if (Earlier() is { } since)
            {
                yield return new QuizQuestion
                {
                    Level = Kids,
                    Key = key,
                    Text = $"Has {measure.Subject} gone up or down since {When(since)}?",
                    Options = ["Gone up", "Gone down"],
                    Answer = latest.Value > since.Value ? 0 : 1,
                    Explain = $"It went from {Show(since.Value)} in {When(since)} to {Show(latest.Value)} in {When(latest)}.",
                    Url = url
                };
            }
        }

        if (format == "year" && points.Count >= 8)
        {
            var top = points.MaxBy(p => p.Value);
            var others = points.Where(p => p.Date != top.Date && p.Value <= top.Value * (1 - measure.Gap)).ToList();
            var contested = points.Any(p => p.Date != top.Date && !Apart(p.Value, top.Value, measure.Gap / 2));

            foreach (var (level, wrong) in new[] { (Kids, 2), (Adults, 3) })
            {
                if (level == Kids ? !measure.Kids : !measure.Adults) continue;
                if (contested || others.Count < wrong) continue;

                // a figure that only ever climbs makes a dull question for a grown-up
                if (level == Adults && top.Date == latest.Date) continue;

                var options = Pick(others, wrong, random).Append(top).OrderBy(p => p.Date).ToList();

                yield return new QuizQuestion
                {
                    Level = level,
                    Key = key,
                    Text = $"In which of these years was {measure.Subject} highest?",
                    Options = options.Select(When).ToList(),
                    Answer = options.IndexOf(top),
                    Explain = $"{Capital(measure.Subject)} was {Show(top.Value)} in {When(top)}, the highest in figures going back to {When(points[0])}.",
                    Url = url
                };
            }
        }

        if (measure.Adults && latest.Value > 0)
        {
            var (options, answer) = Guesses(latest.Value, measure.Step, random);

            if (options != null)
            {
                yield return new QuizQuestion
                {
                    Level = Adults,
                    Key = key,
                    Text = measure.Ask != null
                        ? string.Format(Gb, measure.Ask, When(latest))
                        : $"Roughly what was {measure.Subject} in {When(latest)}?",
                    Options = options.Select(o => measure.Step > 0 ? Show(o) : Rounded(o, spec, measure.Unit)).ToList(),
                    Answer = answer,
                    Explain = $"It was {Show(latest.Value)} in {When(latest)}.",
                    Url = url
                };
            }
        }
    }

    private static IEnumerable<QuizQuestion> ForContest(QuizContest contest, DataCache data, Random random)
    {
        var spec = ChartCatalog.Build(contest.Chart, data);
        if (spec.XType != "datetime") yield break;

        var series = spec.Series.Where(s => !contest.Exclude.Contains(s.Name)).ToList();
        var date = series.SelectMany(Points).Select(p => p.Date).DefaultIfEmpty().Max();

        // each series' figure for the latest date, in the order the chart shows them
        var entries = series
            .Select(s => (s.Name, Latest: Points(s).Where(p => p.Date == date).Select(p => (double?)p.Value).FirstOrDefault()))
            .Where(e => e.Latest != null)
            .Select(e => (e.Name, Value: e.Latest.Value))
            .ToList();
        if (entries.Count < 2) yield break;

        var ranked = entries.OrderByDescending(e => e.Value).ToList();
        if (!Apart(ranked[0].Value, ranked[1].Value, 0.1)) yield break;

        var page = ChartPages.Locate(contest.Chart);

        foreach (var (level, wrong) in new[] { (Kids, 2), (Adults, 3) })
        {
            if (level == Kids && !contest.Kids) continue;

            var shown = Pick(ranked.Skip(1).ToList(), Math.Min(wrong, ranked.Count - 1), random).Append(ranked[0]).ToList();
            var options = entries.Where(shown.Contains).ToList();

            yield return new QuizQuestion
            {
                Level = level,
                Key = contest.Chart,
                Text = string.Format(Gb, contest.Ask, Period(date, "year")),
                Options = options.Select(o => o.Name).ToList(),
                Answer = options.IndexOf(ranked[0]),
                Explain = string.Join(", ", options.OrderByDescending(o => o.Value)
                    .Select(o => $"{o.Name}: {Exact(o.Value, spec, contest.Unit)}")) + ".",
                Url = page == null ? null : $"/Charts/{page.Value.Stub}#{page.Value.SectionId}"
            };
        }
    }

    /// <summary>
    /// Four choices for a guess, in rising order, with the real figure rounded so it does not stand out.
    /// With a step the real figure is kept as it is and the others are spaced evenly around it.
    /// Returns nothing where the choices would not be distinct.
    /// </summary>
    private static (List<double> Options, int Answer) Guesses(double value, double step, Random random)
    {
        var answer = random.Next(4);
        var right = step > 0 ? value : Significant(value, 2);

        // an evenly spaced set must not run below zero
        if (step > 0) answer = Math.Min(answer, (int)Math.Floor((right - step / 4) / step));
        if (answer < 0) return (null, 0);

        var options = Enumerable.Range(0, 4)
            .Select(i => step > 0 ? right + (i - answer) * step : Significant(right * Math.Pow(1.5, i - answer), 2))
            .ToList();

        return options.Distinct().Count() == 4 && options[0] > 0 ? (options, answer) : (null, 0);
    }

    private static bool Apart(double a, double b, double gap) =>
        Math.Abs(a - b) >= gap * Math.Max(Math.Abs(a), Math.Abs(b)) && a != b;

    private static List<T> Pick<T>(List<T> from, int count, Random random) =>
        from.OrderBy(_ => random.Next()).Take(count).ToList();

    private static double Significant(double value, int figures)
    {
        if (value == 0) return 0;
        var scale = Math.Pow(10, Math.Floor(Math.Log10(Math.Abs(value))) + 1 - figures);
        return Math.Round(value / scale) * scale;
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
        "month" => date.ToString("MMMM yyyy", Gb),
        "quarter" => $"Q{(date.Month - 1) / 3 + 1} {date.Year}",
        _ => date.Year.ToString(CultureInfo.InvariantCulture)
    };

    /// <summary>The figure as the chart shows it.</summary>
    private static string Exact(double value, ChartSpec spec, string unit) =>
        (value < 0 ? "−" : "") + spec.Prefix + Math.Abs(value).ToString("N" + spec.Decimals, Gb) + (unit ?? spec.Suffix);

    /// <summary>A rounded choice: no decimals unless the number is small enough to need one.</summary>
    private static string Rounded(double value, ChartSpec spec, string unit)
    {
        var decimals = value < 10 && value != Math.Round(value) ? 1 : 0;
        return spec.Prefix + value.ToString("N" + decimals, Gb) + (unit ?? spec.Suffix);
    }

    private static string Capital(string text) => char.ToUpper(text[0], Gb) + text[1..];
}
