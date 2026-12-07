using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using DataGg.Core.Types;

namespace DataGg.Web.Charts;

public record OutlookPoint(double X, double Y);

/// <summary>A dashed line on an outlook chart: where a trend would lead.</summary>
public record OutlookLine(List<OutlookPoint> Points, bool Second = false);

/// <summary>
/// One entry on the Outlook page: what the published figures say so far, and where the trend would
/// lead if it carried on. Nothing here is a dataset. The projections are arithmetic on the published
/// figures, shown with their working, and they never go into the API, the facts or the quiz.
/// </summary>
public class OutlookItem
{
    public string Id { get; init; }
    public string Topic { get; init; }

    /// <summary>A short name for the links at the top of the page.</summary>
    public string Nav { get; init; }
    public string Headline { get; init; }
    public string Number { get; init; }
    public string NumberLabel { get; init; }
    public List<string> SoFar { get; init; } = [];

    /// <summary>The "if this carries on" sentence. Null where no honest projection can be made.</summary>
    public string Projection { get; init; }

    /// <summary>Why there is no projection, when there is none.</summary>
    public string NoProjection { get; init; }

    public string Method { get; init; }
    public string Caveat { get; init; }
    public string Url { get; init; }

    /// <summary>True for the entry that shows a straight line getting it wrong.</summary>
    public bool Lesson { get; init; }

    /// <summary>How a value on the chart is written, e.g. "£2,138".</summary>
    public Func<double, string> Format { get; init; } = v => Math.Round(v).ToString("N0", CultureInfo.GetCultureInfo("en-GB"));

    public List<OutlookPoint> History { get; init; } = [];
    public List<OutlookLine> Projected { get; init; } = [];
}

public static class Outlook
{
    private static readonly CultureInfo Gb = CultureInfo.GetCultureInfo("en-GB");

    public static List<OutlookItem> Build(DataCache data)
    {
        Func<DataCache, OutlookItem>[] makers =
            [BirthsAndDeaths, Rents, Affordability, ElectricVehicles, SeaTemperature, DairyFarms, InsuranceFund, Banks];

        var items = new List<OutlookItem>();
        foreach (var make in makers)
        {
            OutlookItem item;
            try
            {
                item = make(data);
            }
            catch (Exception)
            {
                // a gap or a change of shape in one dataset must not take the page down; the entry is left out
                item = null;
            }

            if (item != null)
            {
                items.Add(item);
            }
        }

        return items;
    }

    // ---------- the entries ----------

    private static OutlookItem BirthsAndDeaths(DataCache data)
    {
        var years = data.PopulationChanges
            .Select(r => (Quarter: ParseQuarter(r.Date), Row: r))
            .Where(x => x.Quarter != null)
            .GroupBy(x => x.Quarter.Value.Year)
            .Where(g => g.Count() == 4)
            .OrderBy(g => g.Key)
            .Select(g => (Year: g.Key, Births: g.Sum(x => x.Row.Births), Deaths: g.Sum(x => x.Row.Deaths), Net: g.Sum(x => x.Row.NetMigration)))
            .ToList();

        if (years.Count < 6)
        {
            return null;
        }

        var last = years[^1];
        if (last.Deaths <= last.Births)
        {
            return null;
        }

        var since = last.Year;
        for (var i = years.Count - 1; i >= 0 && years[i].Deaths > years[i].Births; i--)
        {
            since = years[i].Year;
        }

        var window = years.TakeLast(10).ToList();
        var births = Fit(window.Select(y => ((double)y.Year, (double)y.Births)));
        var deaths = Fit(window.Select(y => ((double)y.Year, (double)y.Deaths)));
        var target = last.Year + 10;
        if (births.At(target) <= 0)
        {
            return null;
        }

        var loss = Enumerable.Range(last.Year + 1, 10).Sum(y => deaths.At(y) - births.At(y));
        var covered = years.Where(y => y.Year >= since).All(y => y.Net > y.Deaths - y.Births);

        var soFar = new List<string> { $"In {last.Year} there were {N(last.Births)} births and {N(last.Deaths)} deaths." };
        var before = years.FirstOrDefault(y => y.Year == last.Year - 10);
        if (before.Year != 0)
        {
            soFar.Add($"Ten years earlier there were {N(before.Births)} births and {N(before.Deaths)} deaths.");
        }

        if (last.Net > 0)
        {
            soFar.Add($"In {last.Year}, {N(last.Net)} more people moved to the island than left it.");
        }

        var projected = new List<OutlookPoint> { new(last.Year, last.Births - last.Deaths) };
        projected.AddRange(Enumerable.Range(last.Year + 1, 10).Select(y => new OutlookPoint(y, births.At(y) - deaths.At(y))));

        return new OutlookItem
        {
            Id = "births-deaths",
            Nav = "Births and deaths",
            Topic = "Population",
            Headline = since == last.Year
                ? $"Deaths outnumbered births in {last.Year}"
                : $"Deaths have outnumbered births every year since {since}",
            Number = Signed(last.Births - last.Deaths),
            NumberLabel = $"births minus deaths, {last.Year}",
            SoFar = soFar,
            Projection = $"On the trend of the last {window.Count} years, {target} would see about {About(births.At(target), 10)} births and "
                + $"{About(deaths.At(target), 10)} deaths. With nobody moving in or out, the population would be about {About(loss, 100)} smaller by then.",
            Method = $"A straight line fitted to yearly births, and another to yearly deaths, for {window[0].Year} to {last.Year}, carried on for ten years.",
            Caveat = covered
                ? $"More people have arrived than the gap in every year since {since}, and migration swings far more than births or deaths do."
                : "Migration is left out, and it swings far more than births or deaths do.",
            Url = "/Charts/Population#births-deaths",
            Format = v => Signed(v),
            History = years.Select(y => new OutlookPoint(y.Year, y.Births - y.Deaths)).ToList(),
            Projected = [new OutlookLine(projected)]
        };
    }

    private static OutlookItem Rents(DataCache data)
    {
        var rows = data.HousingLocalRents
            .Where(r => r.MonthlyRent != null)
            .Select(r => (Quarter: ParseQuarter(r.Quarter), Rent: r.MonthlyRent.Value))
            .Where(r => r.Quarter != null)
            .Select(r => (Quarter: r.Quarter.Value, r.Rent))
            .OrderBy(r => r.Quarter.X)
            .ToList();

        if (rows.Count == 0)
        {
            return null;
        }

        var last = rows[^1];
        var prior = rows.FirstOrDefault(r => r.Quarter.Year == last.Quarter.Year - 5 && r.Quarter.Q == last.Quarter.Q);
        if (prior.Rent <= 0 || last.Rent <= prior.Rent)
        {
            return null;
        }

        var rate = Math.Pow(last.Rent / prior.Rent, 1 / 5.0) - 1;
        var future = last.Rent * Math.Pow(1 + rate, 10);
        var target = new Quarter(last.Quarter.Year + 10, last.Quarter.Q);

        var soFar = new List<string>
        {
            $"The average local market rent was £{N(prior.Rent)} a month in {prior.Quarter} and £{N(last.Rent)} in {last.Quarter}."
        };

        var shares = data.HousingAffordability
            .Where(r => r.RentToEarnings != null && ParseQuarter(r.Quarter) != null)
            .Select(r => (Quarter: ParseQuarter(r.Quarter).Value, Share: r.RentToEarnings.Value))
            .OrderBy(r => r.Quarter.X)
            .ToList();
        if (shares.Count > 0)
        {
            var low = shares.MinBy(s => s.Share);
            var latest = shares[^1];
            if (latest.Share > low.Share)
            {
                soFar.Add($"A year's rent was {low.Share * 100:0}% of median earnings in {low.Quarter} and {latest.Share * 100:0}% in {latest.Quarter}.");
            }
        }

        string caveat = "Rents do not rise at a steady rate, so the answer moves with the five years you start from.";
        var earlier = rows.FirstOrDefault(r => r.Quarter.Year == prior.Quarter.Year - 5 && r.Quarter.Q == prior.Quarter.Q);
        if (earlier.Rent > 0)
        {
            var earlierRate = Math.Pow(prior.Rent / earlier.Rent, 1 / 5.0) - 1;
            caveat = $"Rents do not rise at a steady rate. The same sum done in {prior.Quarter} would have used {earlierRate * 100:0.0}% a year.";
        }

        var projected = Enumerable.Range(0, 11)
            .Select(i => new OutlookPoint(last.Quarter.X + i, last.Rent * Math.Pow(1 + rate, i)))
            .ToList();

        return new OutlookItem
        {
            Id = "rents",
            Nav = "Rents",
            Topic = "Housing",
            Headline = $"Rents are up {(last.Rent / prior.Rent - 1) * 100:0}% in five years",
            Number = $"£{N(last.Rent)}",
            NumberLabel = $"average monthly rent, {last.Quarter}",
            SoFar = soFar,
            Projection = $"At the same pace, {rate * 100:0.0}% a year, the average rent would be about £{About(future, 50)} a month by {target}.",
            Method = "The yearly growth rate over the last five years, compounded for ten more.",
            Caveat = caveat,
            Url = "/Charts/Housing#rents",
            Format = v => "£" + N(v),
            History = rows.Select(r => new OutlookPoint(r.Quarter.X, r.Rent)).ToList(),
            Projected = [new OutlookLine(projected)]
        };
    }

    private static OutlookItem Affordability(DataCache data)
    {
        var rows = data.HousingAffordability
            .Where(r => r.PriceToEarnings != null && ParseQuarter(r.Quarter) != null)
            .Select(r => (Quarter: ParseQuarter(r.Quarter).Value, Ratio: r.PriceToEarnings.Value))
            .OrderBy(r => r.Quarter.X)
            .ToList();

        if (rows.Count < 8)
        {
            return null;
        }

        var first = rows[0];
        var last = rows[^1];
        var low = rows.MinBy(r => r.Ratio);
        var high = rows.MaxBy(r => r.Ratio);

        return new OutlookItem
        {
            Id = "house-prices",
            Nav = "House prices",
            Topic = "Housing",
            Headline = last.Ratio < first.Ratio
                ? $"A house costs {last.Ratio:0.0} years of earnings, less than in {first.Quarter.Year}"
                : last.Ratio > first.Ratio
                    ? $"A house costs {last.Ratio:0.0} years of earnings, more than in {first.Quarter.Year}"
                    : $"A house costs {last.Ratio:0.0} years of earnings, the same as in {first.Quarter.Year}",
            Number = $"{last.Ratio:0.0}×",
            NumberLabel = $"average price as a multiple of median earnings, {last.Quarter}",
            SoFar =
            [
                $"The average local market house cost {first.Ratio:0.0} times median yearly earnings in {first.Quarter} and {last.Ratio:0.0} times in {last.Quarter}.",
                $"It has been as low as {low.Ratio:0.0} ({low.Quarter}) and as high as {high.Ratio:0.0} ({high.Quarter})."
            ],
            NoProjection = "No projection. The ratio has fallen and risen again with no steady direction, so a straight line through it would say nothing useful.",
            Method = "The States' own price to earnings ratio, as published. Nothing is worked out here.",
            Caveat = "The ratio sets the average price against one median wage. It does not show deposits, interest rates or what a household can borrow.",
            Url = "/Charts/Housing#affordability",
            Format = v => v.ToString("0.0", Gb) + "×",
            History = rows.Select(r => new OutlookPoint(r.Quarter.X, r.Ratio)).ToList()
        };
    }

    private static OutlookItem ElectricVehicles(DataCache data)
    {
        var rows = data.TransportElectricVehicles
            .Where(r => r.Electric != null)
            .OrderBy(r => r.Year)
            .Select(r => (Year: (int)r.Year, Count: r.Electric.Value))
            .ToList();

        if (rows.Count < 4)
        {
            return null;
        }

        var first = rows[0];
        var last = rows[^1];
        var back = rows.FirstOrDefault(r => r.Year == last.Year - 3);
        var registered = data.TransportRegisteredVehicles.FirstOrDefault(r => r.Year == last.Year);
        if (back.Count <= 0 || registered == null || last.Count <= back.Count)
        {
            return null;
        }

        double fleet = registered.MotorVehiclesPrivate + registered.MotorVehiclesCommercial;
        var half = fleet / 2;
        if (last.Count >= half)
        {
            return null;
        }

        var added = (last.Count - back.Count) / 3;
        var rate = Math.Pow(last.Count / back.Count, 1 / 3.0) - 1;
        var steadyYears = (half - last.Count) / added;
        var growingYears = Math.Log(half / last.Count) / Math.Log(1 + rate);
        var span = (int)Math.Ceiling(growingYears);

        var growing = Enumerable.Range(0, span + 1)
            .Select(i => new OutlookPoint(last.Year + i, Math.Min(half, last.Count * Math.Pow(1 + rate, i))))
            .ToList();
        var steady = new List<OutlookPoint> { new(last.Year, last.Count), new(last.Year + span, Math.Min(half, last.Count + added * span)) };

        return new OutlookItem
        {
            Id = "electric-vehicles",
            Nav = "Electric vehicles",
            Topic = "Transport",
            Headline = $"{last.Count / fleet * 100:0.0}% of Guernsey's vehicles are electric",
            Number = N(last.Count),
            NumberLabel = $"electric vehicles registered, end of {last.Year}",
            SoFar =
            [
                $"There were {N(first.Count)} electric vehicles at the end of {first.Year} and {N(last.Count)} at the end of {last.Year}.",
                $"That is {last.Count / fleet * 100:0.0}% of the {N(fleet)} cars and commercial vehicles registered. Motorcycles are not counted."
            ],
            Projection = $"Half of today's fleet is about {About(half, 100)} vehicles. Adding {About(added, 10)} a year, the average of the last three years, "
                + $"gets there around {Math.Round(last.Year + steadyYears):0}. Growing {rate * 100:0}% a year, also the average of the last three years, "
                + $"gets there around {Math.Round(last.Year + growingYears):0}.",
            Method = "Two lines from the same three years. One adds the same number of vehicles each year. The other grows by the same percentage each year.",
            Caveat = "The two answers are decades apart. Which is closer depends on prices, charging and policy, and none of that is in the data.",
            Url = "/Charts/Transport#electric-vehicles",
            History = rows.Select(r => new OutlookPoint(r.Year, r.Count)).ToList(),
            Projected = [new OutlookLine(growing), new OutlookLine(steady, Second: true)]
        };
    }

    private static OutlookItem SeaTemperature(DataCache data)
    {
        var rows = data.WeatherSeaTemperature
            .Where(r => r.Average != null)
            .OrderBy(r => r.Year)
            .Select(r => (Year: (int)r.Year, Average: r.Average.Value))
            .ToList();

        if (rows.Count < 30)
        {
            return null;
        }

        var first = rows[0];
        var last = rows[^1];
        var early = rows.Take(10).ToList();
        var late = rows.TakeLast(10).ToList();
        var earlyAverage = Math.Round(early.Average(r => r.Average), 1);
        var lateAverage = Math.Round(late.Average(r => r.Average), 1);
        var line = Fit(rows.Select(r => ((double)r.Year, r.Average)));
        if (lateAverage <= earlyAverage || line.Slope <= 0)
        {
            return null;
        }

        var target = last.Year < 2045 ? 2050 : last.Year + 25;
        var earlyLabel = first.Year % 10 == 0 && early[^1].Year == first.Year + 9 ? $"the {first.Year}s" : $"{first.Year} to {early[^1].Year}";

        return new OutlookItem
        {
            Id = "sea-temperature",
            Nav = "Sea temperature",
            Topic = "Weather",
            Headline = $"The sea is {lateAverage - earlyAverage:0.0}°C warmer than in {earlyLabel}",
            Number = $"{last.Average:0.0}°C",
            NumberLabel = $"average sea temperature, {last.Year}",
            SoFar =
            [
                $"The sea averaged {earlyAverage:0.0}°C over {first.Year} to {early[^1].Year} and {lateAverage:0.0}°C over {late[0].Year} to {last.Year}.",
                $"Across the whole record it has warmed by about {line.Slope * 10:0.0}°C a decade."
            ],
            Projection = $"On that trend the yearly average would be about {line.At(target):0.0}°C by {target}.",
            Method = $"A straight line fitted to every yearly average from {first.Year} to {last.Year}.",
            Caveat = "This is arithmetic on one set of readings, not a climate model.",
            Url = "/Charts/Weather#sea-temperature",
            Format = v => v.ToString("0.0", Gb) + "°C",
            History = rows.Select(r => new OutlookPoint(r.Year, r.Average)).ToList(),
            Projected = [new OutlookLine([new(last.Year, line.At(last.Year)), new(target, line.At(target))])]
        };
    }

    private static OutlookItem DairyFarms(DataCache data)
    {
        var rows = data.EnvironmentCattle
            .Where(r => r.DairyFarms != null)
            .OrderBy(r => r.Year)
            .ToList();

        if (rows.Count < 6)
        {
            return null;
        }

        var first = rows[0];
        var last = rows[^1];
        var line = Fit(rows.Select(r => ((double)r.Year, r.DairyFarms.Value)));
        if (line.Slope >= 0 || last.DairyFarms >= first.DairyFarms)
        {
            return null;
        }

        var end = line.Zero;
        var held = rows.AsEnumerable().Reverse().TakeWhile(r => r.DairyFarms == last.DairyFarms).Count();

        var soFar = new List<string>
        {
            $"There were {N(first.DairyFarms.Value)} dairy farms at the end of {first.Year} and {N(last.DairyFarms.Value)} at the end of {last.Year}."
        };
        if (held >= 2)
        {
            soFar.Add($"The number has been {N(last.DairyFarms.Value)} at each of the last {Words(held)} counts.");
        }

        if (first.Total != null && last.Total != null)
        {
            soFar.Add($"The island's herd has gone from {N(first.Total.Value)} cattle to {N(last.Total.Value)}.");
        }

        return new OutlookItem
        {
            Id = "dairy-farms",
            Nav = "Dairy farms",
            Topic = "Environment",
            Headline = $"Guernsey has {N(last.DairyFarms.Value)} dairy farms, down from {N(first.DairyFarms.Value)} in {first.Year}",
            Number = N(last.DairyFarms.Value),
            NumberLabel = $"dairy farms, end of {last.Year}",
            SoFar = soFar,
            Projection = $"On that trend the last dairy farm would close around {Math.Round(end):0}.",
            Method = $"A straight line fitted to the count at the end of each year from {first.Year} to {last.Year}, followed down to zero.",
            Caveat = "Farms close one at a time, each for its own reasons. With numbers this small, one decision moves the line.",
            Url = "/Charts/Environment#cattle",
            History = rows.Select(r => new OutlookPoint(r.Year, r.DairyFarms.Value)).ToList(),
            Projected = [new OutlookLine([new(last.Year, line.At(last.Year)), new(end, 0)])]
        };
    }

    private static OutlookItem InsuranceFund(DataCache data)
    {
        var rows = data.BenefitsInsuranceFund
            .Where(r => r.NetAssets != null)
            .OrderBy(r => r.Year)
            .ToList();

        if (rows.Count < 6)
        {
            return null;
        }

        var last = rows[^1];
        var earlier = rows.FirstOrDefault(r => r.Year < last.Year && r.NetAssets >= last.NetAssets);
        if (earlier == null)
        {
            return null;
        }

        var peak = rows.MaxBy(r => r.NetAssets);
        var then = $"It held £{earlier.NetAssets:0.0} million at the end of {earlier.Year}";
        then += peak.Year == earlier.Year ? ", the most it has held." : $", and the most it has held is £{peak.NetAssets:0.0} million, in {peak.Year}.";

        return new OutlookItem
        {
            Id = "insurance-fund",
            Nav = "Pension fund",
            Topic = "Benefits",
            Headline = $"The pension fund is smaller than it was in {earlier.Year}",
            Number = $"£{last.NetAssets:0.0}m",
            NumberLabel = $"Guernsey Insurance Fund net assets, end of {last.Year}",
            SoFar =
            [
                $"The Guernsey Insurance Fund, which pays the States pension, held £{last.NetAssets:0.0} million at the end of {last.Year}.",
                then
            ],
            NoProjection = "No projection. The fund's value moves with investment markets as well as with pensions paid, and the accounting rules "
                + "changed in 2020 and 2021, so a straight line through it would mislead.",
            Method = "Net assets from the fund's accounts, as published. Nothing is worked out here.",
            Caveat = "These are cash figures. They are not adjusted for inflation, so the fund buys less than the same number did in earlier years.",
            Url = "/Charts/Benefits#insurance-fund",
            Format = v => "£" + v.ToString("0.0", Gb) + "m",
            History = rows.Select(r => new OutlookPoint(r.Year, r.NetAssets.Value)).ToList()
        };
    }

    private static OutlookItem Banks(DataCache data)
    {
        var rows = data.FinanceBanking
            .Where(r => r.BankingLicences != null && ParseQuarter(r.Quarter) != null)
            .Select(r => (Quarter: ParseQuarter(r.Quarter).Value, Count: (double)r.BankingLicences.Value))
            .OrderBy(r => r.Quarter.X)
            .ToList();

        if (rows.Count < 40)
        {
            return null;
        }

        var last = rows[^1];
        var most = rows.Max(r => r.Count);
        var peak = rows.Last(r => r.Count == most);
        var cutoff = last.Quarter.X - 5;
        var fitted = rows.Where(r => r.Quarter.X >= peak.Quarter.X && r.Quarter.X <= cutoff).ToList();
        if (fitted.Count < 20)
        {
            return null;
        }

        var line = Fit(fitted.Select(r => (r.Quarter.X, r.Count)));
        var expected = Math.Max(0, line.At(last.Quarter.X));
        if (line.Slope >= 0 || expected > last.Count - 3)
        {
            // the line would have been about right, so there is no lesson to show
            return null;
        }

        var steady = rows.AsEnumerable().Reverse().TakeWhile(r => Math.Abs(r.Count - last.Count) <= 1).ToList();
        var soFar = new List<string> { $"There were {N(peak.Count)} licensed banks in {peak.Quarter} and {N(last.Count)} in {last.Quarter}." };
        if (steady.Count >= 8)
        {
            var from = steady[^1];
            var lowest = steady.Min(r => r.Count);
            var highest = steady.Max(r => r.Count);
            soFar.Add(lowest == highest
                ? $"The number has been {N(lowest)} since {from.Quarter}."
                : highest - lowest == 1
                    ? $"The number has been {N(lowest)} or {N(highest)} since {from.Quarter}."
                    : $"The number has stayed between {N(lowest)} and {N(highest)} since {from.Quarter}.");
        }

        var cutoffYear = fitted[^1].Quarter.Year;
        var none = (int)Math.Floor(line.Zero);
        var verdict = none <= last.Quarter.Year || Math.Round(expected) < 1
            ? $"A straight line through {peak.Quarter.Year} to {cutoffYear} said the last bank would have gone by {none}."
            : $"A straight line through {peak.Quarter.Year} to {cutoffYear} said there would be about {Math.Round(expected):0} by {last.Quarter.Year}, and none by {none}.";

        var endX = Math.Min(last.Quarter.X, line.Zero);

        return new OutlookItem
        {
            Id = "banks",
            Nav = "Banks",
            Topic = "Finance",
            Headline = $"Guernsey has {N(last.Count)} licensed banks, down from {N(peak.Count)} in {peak.Quarter.Year}",
            Number = N(last.Count),
            NumberLabel = $"licensed banks, {last.Quarter}",
            SoFar = soFar,
            Projection = $"{verdict} There are {N(last.Count)}.",
            Method = "A straight line fitted to the quarterly count from its peak to five years ago, then set against what happened.",
            Caveat = "This one is here as a warning about the rest of the page. Straight lines miss turning points.",
            Url = "/Charts/Finance#licences",
            Lesson = true,
            History = rows.Select(r => new OutlookPoint(r.Quarter.X, r.Count)).ToList(),
            Projected = [new OutlookLine([new(fitted[^1].Quarter.X, line.At(fitted[^1].Quarter.X)), new(endX, Math.Max(0, line.At(endX)))])]
        };
    }

    // ---------- the small chart ----------

    /// <summary>The published figures as a solid line and each projection as a dashed one.</summary>
    public static string Svg(OutlookItem item)
    {
        const double width = 560, height = 240, left = 10, right = 10, top = 28, bottom = 26;

        var all = item.History.Concat(item.Projected.SelectMany(p => p.Points)).ToList();
        if (item.History.Count < 2)
        {
            return string.Empty;
        }

        double minX = all.Min(p => p.X), maxX = all.Max(p => p.X), minY = all.Min(p => p.Y), maxY = all.Max(p => p.Y);
        if (maxY - minY < 1e-9)
        {
            maxY = minY + 1;
        }

        var pad = (maxY - minY) * 0.06;
        minY -= pad;
        maxY += pad;

        string X(double x) => (left + (x - minX) / (maxX - minX) * (width - left - right)).ToString("0.#", CultureInfo.InvariantCulture);
        string Y(double y) => (top + (maxY - y) / (maxY - minY) * (height - top - bottom)).ToString("0.#", CultureInfo.InvariantCulture);
        string Path(IEnumerable<OutlookPoint> points) => string.Join(" ", points.Select(p => $"{X(p.X)},{Y(p.Y)}"));

        var svg = new StringBuilder();
        svg.Append(CultureInfo.InvariantCulture, $"<svg class=\"outlook-chart\" viewBox=\"0 0 {width} {height}\" role=\"img\" aria-label=\"{System.Net.WebUtility.HtmlEncode(item.Headline)}\">");

        if (minY < 0 && maxY > 0)
        {
            svg.Append(CultureInfo.InvariantCulture, $"<line class=\"outlook-zero\" x1=\"{left}\" x2=\"{width - right}\" y1=\"{Y(0)}\" y2=\"{Y(0)}\"/>");
        }

        svg.Append($"<polyline class=\"outlook-history\" points=\"{Path(item.History)}\"/>");
        foreach (var line in item.Projected)
        {
            svg.Append($"<polyline class=\"outlook-projected{(line.Second ? " outlook-projected-second" : "")}\" points=\"{Path(line.Points)}\"/>");
        }

        var end = item.History[^1];
        svg.Append($"<circle class=\"outlook-dot\" cx=\"{X(end.X)}\" cy=\"{Y(end.Y)}\" r=\"4\"/>");

        // the values at the start and end of the published figures, and where each projection ends
        string Label(OutlookPoint p, string css = null)
        {
            var px = left + (p.X - minX) / (maxX - minX) * (width - left - right);
            var anchor = px < 60 ? "start" : px > width - 60 ? "end" : "middle";
            var py = top + (maxY - p.Y) / (maxY - minY) * (height - top - bottom) - 10;
            return $"<text class=\"outlook-value{(css == null ? "" : " " + css)}\" x=\"{X(p.X)}\" y=\"{py.ToString("0.#", CultureInfo.InvariantCulture)}\" text-anchor=\"{anchor}\">{System.Net.WebUtility.HtmlEncode(css == null ? item.Format(p.Y) : "≈ " + item.Format(Rounded(p.Y)))}</text>";
        }

        svg.Append(Label(item.History[0]));
        svg.Append(Label(end));
        foreach (var line in item.Projected.Where(l => l.Points.Count > 0 && !item.Lesson))
        {
            svg.Append(Label(line.Points[^1], "outlook-value-projected"));
        }

        // years along the bottom: where the figures start, where they stop, and where the projection ends
        var labelY = (height - 6).ToString("0.#", CultureInfo.InvariantCulture);
        svg.Append($"<text x=\"{X(minX)}\" y=\"{labelY}\">{Math.Floor(minX):0}</text>");
        var endsApart = (maxX - end.X) / (maxX - minX) > 0.14;
        var startsApart = (end.X - minX) / (maxX - minX) > 0.14;
        if (endsApart)
        {
            if (startsApart)
            {
                svg.Append($"<text x=\"{X(end.X)}\" y=\"{labelY}\" text-anchor=\"middle\">{Math.Floor(end.X):0}</text>");
            }

            svg.Append($"<text x=\"{X(maxX)}\" y=\"{labelY}\" text-anchor=\"end\">{Math.Floor(maxX):0}</text>");
        }
        else
        {
            svg.Append($"<text x=\"{X(maxX)}\" y=\"{labelY}\" text-anchor=\"end\">{Math.Floor(end.X):0}</text>");
        }

        svg.Append("</svg>");
        return svg.ToString();
    }

    // ---------- helpers ----------

    /// <summary>A calendar quarter. X places it on a number line of years, so 2024 Q3 is 2024.5.</summary>
    public readonly record struct Quarter(int Year, int Q)
    {
        public double X => Year + (Q - 1) / 4.0;
        public override string ToString() => $"{Year} Q{Q}";
    }

    /// <summary>Reads "2024 Q3" and "Q3 2024".</summary>
    public static Quarter? ParseQuarter(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var parts = text.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2)
        {
            return null;
        }

        var (year, quarter) = parts[0].StartsWith('Q') ? (parts[1], parts[0]) : (parts[0], parts[1]);
        return quarter.Length == 2 && quarter[0] == 'Q'
            && int.TryParse(quarter.AsSpan(1), out var q) && q is >= 1 and <= 4
            && int.TryParse(year, out var y)
                ? new Quarter(y, q)
                : null;
    }

    /// <summary>A least squares straight line.</summary>
    public readonly record struct Line(double Intercept, double Slope)
    {
        public double At(double x) => Intercept + Slope * x;
        public double Zero => -Intercept / Slope;
    }

    public static Line Fit(IEnumerable<(double X, double Y)> points)
    {
        var list = points.ToList();
        double n = list.Count, sx = list.Sum(p => p.X), sy = list.Sum(p => p.Y);
        double sxx = list.Sum(p => p.X * p.X), sxy = list.Sum(p => p.X * p.Y);
        var slope = (n * sxy - sx * sy) / (n * sxx - sx * sx);
        return new Line((sy - slope * sx) / n, slope);
    }

    /// <summary>Three significant figures, so a projected value on a chart does not look exact.</summary>
    private static double Rounded(double value)
    {
        if (value == 0)
        {
            return 0;
        }

        var scale = Math.Pow(10, Math.Floor(Math.Log10(Math.Abs(value))) - 2);
        return Math.Round(value / scale) * scale;
    }

    private static string N(double value) => Math.Round(value).ToString("N0", Gb);

    private static string Signed(double value) => value < 0 ? "−" + N(-value) : "+" + N(value);

    /// <summary>A projected figure rounded so it does not look more exact than it is.</summary>
    private static string About(double value, int step) => (Math.Round(value / step) * step).ToString("N0", Gb);

    private static string Words(int count) => count switch
    {
        2 => "two", 3 => "three", 4 => "four", 5 => "five", 6 => "six", 7 => "seven", 8 => "eight", 9 => "nine",
        _ => count.ToString(Gb)
    };
}
