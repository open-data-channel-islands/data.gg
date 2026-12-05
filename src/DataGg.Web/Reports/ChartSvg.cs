using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security;
using System.Text;
using DataGg.Web.Charts;

namespace DataGg.Web.Reports;

/// <summary>
/// Draws a <see cref="ChartSpec"/> as a static SVG for the PDF report. On the site the same specs are
/// drawn by Highcharts in the browser (wwwroot/js/site.js); this follows its colours and rules so a
/// printed chart looks like the one on the page.
/// </summary>
public static class ChartSvg
{
    /// <summary>The site's series colours, in the same fixed order as the --series tokens in site.css.</summary>
    public static readonly string[] Colours =
        ["#257de0", "#f47230", "#00b894", "#f2a600", "#ee7fac", "#008a17", "#6a4ce2", "#ec4647"];

    private const string Ink = "#191919";
    private const string Ink2 = "#666666";
    private const string Grid = "#e7e7e7";
    private const string Axis = "#c2c2c2";
    private const string Font = "Lato";
    private const double Small = 7.5;

    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private static readonly CultureInfo Gb = CultureInfo.GetCultureInfo("en-GB");

    private readonly record struct Pt(double X, double? Y);

    private sealed record Line(string Name, List<Pt> Points, string Colour, double Stroke = 1.5);

    /// <summary>The chart as an SVG document, <paramref name="width"/> points wide and as tall as it needs.</summary>
    public static string Render(ChartSpec spec, double width = 515)
    {
        if (spec.Multiples) return Multiples(spec, width);
        return spec.Kind == "bar" && spec.XType == "category" ? Bars(spec, width) : Plot(spec, width);
    }

    // ---------- line, area and column charts ----------

    private static string Plot(ChartSpec spec, double width)
    {
        var datetime = spec.XType == "datetime";
        var column = spec.Kind == "column" || spec.Kind == "bar";
        var area = spec.Kind == "area";
        var lines = Lines(spec, out var legend);
        var svg = new StringBuilder();

        var xs = datetime
            ? lines.SelectMany(l => l.Points).Select(p => p.X).Distinct().OrderBy(x => x).ToList()
            : Enumerable.Range(0, spec.Categories?.Length ?? 0).Select(i => (double)i).ToList();
        if (xs.Count == 0) return Empty(width);

        var (low, high) = Extent(spec, lines, column || area || spec.Stacked);
        var ticks = Ticks(low, high, 5);
        low = ticks[0];
        high = ticks[^1];
        var step = ticks.Count > 1 ? ticks[1] - ticks[0] : 1;
        var labels = ticks.Select(t => AxisLabel(spec, t, step)).ToList();

        const double top = 8;
        const double plotHeight = 170;
        var left = labels.Max(l => TextWidth(l, Small)) + 8 + (spec.YTitle == null ? 0 : 12);
        var right = 10d;
        var plotWidth = width - left - right;
        var bottom = top + plotHeight;

        // where a value sits across the plot: evenly spaced slots for columns and categories, true time for lines
        var banded = column || !datetime;
        var gap = datetime ? MinGap(xs) : 1;
        var slots = datetime ? Math.Max(1, (int)Math.Round((xs[^1] - xs[0]) / gap) + 1) : xs.Count;
        var slotWidth = plotWidth / slots;

        double X(double x) => banded
            ? left + ((x - xs[0]) / gap + 0.5) * slotWidth
            : xs[^1] > xs[0] ? left + (x - xs[0]) / (xs[^1] - xs[0]) * plotWidth : left + plotWidth / 2;

        double Y(double y) => bottom - (y - low) / (high - low) * plotHeight;

        for (var i = 0; i < ticks.Count; i++)
        {
            var y = Y(ticks[i]);
            svg.Append(Rule(left, y, left + plotWidth, y, Grid));
            svg.Append(Text(left - 5, y + 2.6, labels[i], Small, Ink2, "end"));
        }

        if (spec.YTitle != null)
        {
            svg.Append(Inv, $"<text transform=\"translate(8 {top + plotHeight / 2:0.#}) rotate(-90)\" text-anchor=\"middle\" font-family=\"{Font}\" font-size=\"{Small}\" fill=\"{Ink2}\">{Esc(spec.YTitle)}</text>");
        }

        if (column)
        {
            Columns(svg, spec, lines, xs, X, Y, slotWidth, low, high);
        }
        else if (area && spec.Stacked)
        {
            StackedAreas(svg, lines, xs, X, Y);
        }
        else
        {
            foreach (var line in lines)
            {
                if (area) svg.Append(AreaFill(line, X, Y, Y(Math.Clamp(0, low, high))));
                svg.Append(Path(line, X, Y));
            }
        }

        var baseline = Y(Math.Clamp(0, low, high));
        svg.Append(Rule(left, baseline, left + plotWidth, baseline, Axis));
        if (baseline < bottom - 0.5) svg.Append(Rule(left, bottom, left + plotWidth, bottom, Grid));

        var labelY = bottom + 11;
        if (datetime)
        {
            foreach (var (x, label) in DateTicks(spec, xs, plotWidth))
            {
                var px = X(x);
                if (px < left - 0.5 || px > left + plotWidth + 0.5) continue;
                svg.Append(Rule(px, bottom, px, bottom + 3, Axis));
                svg.Append(Text(px, labelY, label, Small, Ink2, "middle"));
            }
        }
        else
        {
            var widest = spec.Categories.Max(c => TextWidth(c, Small)) + 6;
            var every = Math.Max(1, (int)Math.Ceiling(widest / slotWidth));
            for (var i = 0; i < spec.Categories.Length; i += every)
            {
                svg.Append(Text(X(i), labelY, spec.Categories[i], Small, Ink2, "middle"));
            }
        }

        var height = labelY + 6;
        if (legend.Count > 1) height = Legend(svg, legend, left, height + 6, width - left);

        return Wrap(svg, width, height);
    }

    private static void Columns(StringBuilder svg, ChartSpec spec, List<Line> lines, List<double> xs,
        Func<double, double> x, Func<double, double> y, double slotWidth, double low, double high)
    {
        var zero = y(Math.Clamp(0, low, high));
        var group = slotWidth * (slotWidth > 6 ? 0.84 : 0.92);

        if (spec.Stacked)
        {
            var up = xs.ToDictionary(v => v, _ => 0d);
            var down = xs.ToDictionary(v => v, _ => 0d);

            foreach (var line in lines)
            {
                foreach (var p in line.Points.Where(p => p.Y is not null and not 0 && up.ContainsKey(p.X)))
                {
                    var stack = p.Y > 0 ? up : down;
                    var from = stack[p.X];
                    stack[p.X] = from + p.Y.Value;
                    svg.Append(Bar(x(p.X) - group / 2, y(from), group, y(stack[p.X]), line.Colour, true));
                }
            }

            return;
        }

        var each = group / lines.Count;
        for (var s = 0; s < lines.Count; s++)
        {
            foreach (var p in lines[s].Points.Where(p => p.Y != null))
            {
                svg.Append(Bar(x(p.X) - group / 2 + s * each, zero, each, y(p.Y.Value), lines[s].Colour, lines.Count > 1 && each > 3));
            }
        }
    }

    private static string Bar(double left, double from, double width, double to, string colour, bool gap)
    {
        var inset = gap ? Math.Min(0.4, width * 0.1) : 0;
        var top = Math.Min(from, to);
        return string.Create(Inv, $"<rect x=\"{left + inset:0.##}\" y=\"{top:0.##}\" width=\"{Math.Max(0.3, width - inset * 2):0.##}\" height=\"{Math.Max(0, Math.Abs(from - to)):0.##}\" fill=\"{colour}\"/>");
    }

    private static void StackedAreas(StringBuilder svg, List<Line> lines, List<double> xs,
        Func<double, double> x, Func<double, double> y)
    {
        var below = xs.ToDictionary(v => v, _ => 0d);

        foreach (var line in lines)
        {
            var values = line.Points.GroupBy(p => p.X).ToDictionary(g => g.Key, g => g.First().Y ?? 0);
            var lower = xs.Select(v => (X: v, Y: below[v])).ToList();
            foreach (var v in xs) below[v] += values.GetValueOrDefault(v);
            var upper = xs.Select(v => (X: v, Y: below[v])).ToList();

            var d = new StringBuilder();
            for (var i = 0; i < upper.Count; i++) d.Append(Inv, $"{(i == 0 ? 'M' : 'L')}{x(upper[i].X):0.##} {y(upper[i].Y):0.##}");
            for (var i = lower.Count - 1; i >= 0; i--) d.Append(Inv, $"L{x(lower[i].X):0.##} {y(lower[i].Y):0.##}");
            svg.Append(Inv, $"<path d=\"{d}Z\" fill=\"{line.Colour}\" fill-opacity=\"0.85\" stroke=\"#ffffff\" stroke-width=\"0.5\"/>");
        }
    }

    private static string Path(Line line, Func<double, double> x, Func<double, double> y)
    {
        var d = new StringBuilder();
        var dots = new StringBuilder();
        var pen = false;
        var run = 0;
        Pt last = default;

        void EndRun()
        {
            // a value with gaps either side has no line through it, so it gets a dot
            if (run == 1) dots.Append(Inv, $"<circle cx=\"{x(last.X):0.##}\" cy=\"{y(last.Y.Value):0.##}\" r=\"1.6\" fill=\"{line.Colour}\"/>");
            run = 0;
        }

        foreach (var p in line.Points)
        {
            if (p.Y == null)
            {
                EndRun();
                pen = false;
                continue;
            }

            d.Append(Inv, $"{(pen ? 'L' : 'M')}{x(p.X):0.##} {y(p.Y.Value):0.##}");
            pen = true;
            run++;
            last = p;
        }

        EndRun();

        return string.Create(Inv, $"<path d=\"{d}\" fill=\"none\" stroke=\"{line.Colour}\" stroke-width=\"{line.Stroke}\" stroke-linejoin=\"round\" stroke-linecap=\"round\"/>{dots}");
    }

    private static string AreaFill(Line line, Func<double, double> x, Func<double, double> y, double baseline)
    {
        var svg = new StringBuilder();
        var run = new List<Pt>();

        void Flush()
        {
            if (run.Count > 1)
            {
                var d = new StringBuilder();
                d.Append(Inv, $"M{x(run[0].X):0.##} {baseline:0.##}");
                foreach (var p in run) d.Append(Inv, $"L{x(p.X):0.##} {y(p.Y.Value):0.##}");
                d.Append(Inv, $"L{x(run[^1].X):0.##} {baseline:0.##}Z");
                svg.Append(Inv, $"<path d=\"{d}\" fill=\"{line.Colour}\" fill-opacity=\"0.12\"/>");
            }

            run.Clear();
        }

        foreach (var p in line.Points)
        {
            if (p.Y == null) Flush();
            else run.Add(p);
        }

        Flush();
        return svg.ToString();
    }

    // ---------- horizontal bars, for rankings with long names ----------

    private static string Bars(ChartSpec spec, double width)
    {
        var lines = Lines(spec, out var legend);
        var categories = spec.Categories ?? [];
        if (categories.Length == 0 || lines.Count == 0) return Empty(width);

        var svg = new StringBuilder();
        var grouped = !spec.Stacked && lines.Count > 1;
        var single = lines.Count == 1;

        var (low, high) = Extent(spec, lines, true);
        var ticks = Ticks(low, high, 5);
        low = ticks[0];
        high = ticks[^1];
        var step = ticks.Count > 1 ? ticks[1] - ticks[0] : 1;

        var left = Math.Min(190, categories.Max(c => TextWidth(c, Small)) + 8);
        var valueRoom = single ? lines[0].Points.Max(p => TextWidth(Value(spec, p.Y ?? 0), Small)) + 6 : 12;
        var plotWidth = width - left - valueRoom;
        var rowHeight = grouped ? Math.Max(15, lines.Count * 7 + 5) : 15d;
        const double top = 4;
        var bottom = top + rowHeight * categories.Length;

        double X(double v) => left + (v - low) / (high - low) * plotWidth;

        foreach (var tick in ticks)
        {
            svg.Append(Rule(X(tick), top, X(tick), bottom, Grid));
            svg.Append(Text(X(tick), bottom + 10, AxisLabel(spec, tick, step), Small, Ink2, "middle"));
        }

        var zero = X(Math.Clamp(0, low, high));
        var thickness = grouped ? (rowHeight - 5) / lines.Count : rowHeight - 5;

        for (var c = 0; c < categories.Length; c++)
        {
            var rowTop = top + c * rowHeight + 2.5;
            svg.Append(Text(left - 6, rowTop + (rowHeight - 5) / 2 + 2.6, Fit(categories[c], left - 8, Small), Small, Ink, "end"));

            double up = 0, down = 0;
            for (var s = 0; s < lines.Count; s++)
            {
                var value = c < lines[s].Points.Count ? lines[s].Points[c].Y : null;
                if (value == null) continue;

                double from = 0, to = value.Value;
                if (spec.Stacked)
                {
                    from = value > 0 ? up : down;
                    to = from + value.Value;
                    if (value > 0) up = to; else down = to;
                }

                var y = grouped ? rowTop + s * thickness : rowTop;
                var x0 = Math.Min(X(from), X(to));
                svg.Append(Inv, $"<rect x=\"{x0:0.##}\" y=\"{y:0.##}\" width=\"{Math.Abs(X(to) - X(from)):0.##}\" height=\"{Math.Max(1, thickness - (grouped ? 0.6 : 0)):0.##}\" fill=\"{lines[s].Colour}\"/>");

                if (single)
                {
                    svg.Append(Text(Math.Max(X(to), zero) + 4, rowTop + thickness / 2 + 2.6, Value(spec, value.Value), Small, Ink2, "start"));
                }
            }
        }

        svg.Append(Rule(zero, top, zero, bottom, Axis));

        var height = bottom + 16;
        if (legend.Count > 1) height = Legend(svg, legend, left, height + 4, width - left);

        return Wrap(svg, width, height);
    }

    // ---------- one small chart per series, on a shared scale ----------

    private static string Multiples(ChartSpec spec, double width)
    {
        var lines = Lines(spec, out _);
        var all = lines.SelectMany(l => l.Points).Where(p => p.Y != null).ToList();
        if (all.Count == 0) return Empty(width);

        var low = Math.Floor(all.Min(p => p.Y.Value) / 50) * 50;
        var high = Math.Ceiling(all.Max(p => p.Y.Value) / 50) * 50;
        if (high <= low) high = low + 50;
        var x0 = all.Min(p => p.X);
        var x1 = all.Max(p => p.X);
        var ticks = new[] { low, (low + high) / 2, high };
        var labels = ticks.Select(t => AxisLabel(spec, t, (high - low) / 2)).ToArray();

        const int perRow = 3;
        const double gutter = 14, title = 12, plotHeight = 62, cellHeight = title + plotHeight + 22;
        var cellWidth = (width - gutter * (perRow - 1)) / perRow;
        var left = labels.Max(l => TextWidth(l, Small)) + 6;
        var plotWidth = cellWidth - left - 4;
        var svg = new StringBuilder();

        for (var i = 0; i < lines.Count; i++)
        {
            var ox = i % perRow * (cellWidth + gutter);
            var oy = i / perRow * cellHeight;
            var bottom = oy + title + plotHeight;

            double X(double x) => x1 > x0 ? ox + left + (x - x0) / (x1 - x0) * plotWidth : ox + left + plotWidth / 2;
            double Y(double y) => bottom - (y - low) / (high - low) * plotHeight;

            svg.Append(Text(ox, oy + 8, Fit(lines[i].Name, cellWidth, 8), 8, Ink, "start", bold: true));

            for (var t = 0; t < ticks.Length; t++)
            {
                svg.Append(Rule(ox + left, Y(ticks[t]), ox + left + plotWidth, Y(ticks[t]), t == 0 ? Axis : Grid));
                svg.Append(Text(ox + left - 4, Y(ticks[t]) + 2.6, labels[t], Small, Ink2, "end"));
            }

            var line = lines[i] with { Colour = Colours[0] };
            svg.Append(AreaFill(line, X, Y, Y(Math.Clamp(0, low, high))));
            svg.Append(Path(line, X, Y));

            if (spec.XType == "datetime")
            {
                svg.Append(Text(ox + left, bottom + 10, DateLabel(spec, x0), Small, Ink2, "start"));
                svg.Append(Text(ox + left + plotWidth, bottom + 10, DateLabel(spec, x1), Small, Ink2, "end"));
            }
        }

        return Wrap(svg, width, Math.Ceiling(lines.Count / (double)perRow) * cellHeight);
    }

    // ---------- shared pieces ----------

    /// <summary>The series as points, coloured as the site colours them, and what the legend should list.</summary>
    private static List<Line> Lines(ChartSpec spec, out List<(string Name, string Colour)> legend)
    {
        var count = spec.Series.Count;
        var highlight = Math.Min(spec.HighlightLast, count);
        var lines = new List<Line>();
        legend = [];

        for (var i = 0; i < count; i++)
        {
            var series = spec.Series[i];
            var points = series.Data.Select((d, index) => d is object[] pair
                ? new Pt(Number(pair[0]) ?? 0, Number(pair[1]))
                : new Pt(index, Number(d))).ToList();

            if (highlight == 0)
            {
                lines.Add(new Line(series.Name, points, Colours[i % Colours.Length]));
                continue;
            }

            // year-on-year lines: the latest years in colour, the rest grey
            var fromEnd = count - 1 - i;
            lines.Add(fromEnd < highlight
                ? new Line(series.Name, points, Colours[fromEnd % Colours.Length], 1.9)
                : new Line(series.Name, points, Axis, 0.75));
        }

        if (highlight == 0)
        {
            legend.AddRange(lines.Select(l => (l.Name, l.Colour)));
        }
        else
        {
            if (count > highlight)
            {
                var first = spec.Series[0].Name;
                var last = spec.Series[count - highlight - 1].Name;
                legend.Add((first == last ? first : $"{first}–{last}", Axis));
            }

            legend.AddRange(lines.Skip(count - highlight).Select(l => (l.Name, l.Colour)));
        }

        return lines;
    }

    private static (double Low, double High) Extent(ChartSpec spec, List<Line> lines, bool fromZero)
    {
        double low, high;

        if (spec.Stacked)
        {
            var groups = lines.SelectMany(l => l.Points).Where(p => p.Y != null).GroupBy(p => p.X).ToList();
            high = groups.Select(g => g.Where(p => p.Y > 0).Sum(p => p.Y.Value)).DefaultIfEmpty(0).Max();
            low = groups.Select(g => g.Where(p => p.Y < 0).Sum(p => p.Y.Value)).DefaultIfEmpty(0).Min();
        }
        else
        {
            var values = lines.SelectMany(l => l.Points).Where(p => p.Y != null).Select(p => p.Y.Value).ToList();
            low = values.DefaultIfEmpty(0).Min();
            high = values.DefaultIfEmpty(1).Max();
        }

        if (fromZero)
        {
            low = Math.Min(0, low);
            high = Math.Max(0, high);
        }

        if (high <= low)
        {
            high = low + (low == 0 ? 1 : Math.Abs(low) * 0.1);
            if (!fromZero) low -= Math.Abs(low) * 0.1;
        }

        return (low, high);
    }

    /// <summary>Round axis values covering the range, about <paramref name="target"/> of them.</summary>
    private static List<double> Ticks(double low, double high, int target)
    {
        var rough = (high - low) / target;
        var magnitude = Math.Pow(10, Math.Floor(Math.Log10(rough)));
        var ratio = rough / magnitude;
        var step = (ratio <= 1 ? 1 : ratio <= 2 ? 2 : ratio <= 2.5 ? 2.5 : ratio <= 5 ? 5 : 10) * magnitude;

        var first = Math.Floor(low / step + 1e-9) * step;
        var ticks = new List<double>();
        for (var v = first; v < high + step - step * 1e-9; v += step) ticks.Add(Math.Round(v, 10));
        if (ticks.Count < 2) ticks.Add(ticks[0] + step);

        return ticks;
    }

    private static string AxisLabel(ChartSpec spec, double value, double step)
    {
        string number;
        if (value == 0) number = "0";
        else if (step >= 250_000) number = (value / 1_000_000).ToString("#,0.##", Gb) + "M";
        else if (step >= 1000) number = (value / 1000).ToString("#,0.##", Gb) + "k";
        else number = value.ToString(step >= 1 && step % 1 == 0 ? "#,0" : step >= 0.1 ? "#,0.0#" : "#,0.00#", Gb);

        return (spec.Prefix ?? "") + number + (spec.Suffix ?? "").Trim();
    }

    private static string Value(ChartSpec spec, double value) =>
        (spec.Prefix ?? "") + value.ToString("N" + spec.Decimals, Gb) + (spec.Suffix ?? "");

    private static double MinGap(List<double> xs)
    {
        var gap = double.MaxValue;
        for (var i = 1; i < xs.Count; i++) gap = Math.Min(gap, xs[i] - xs[i - 1]);
        return gap is double.MaxValue or <= 0 ? 1 : gap;
    }

    private static DateTime Date(double ms) => DateTimeOffset.FromUnixTimeMilliseconds((long)ms).UtcDateTime;

    private static string DateLabel(ChartSpec spec, double ms)
    {
        var date = Date(ms);
        return spec.XFormat switch
        {
            "month" => date.ToString("MMM yyyy", Gb),
            "quarter" => $"Q{(date.Month - 1) / 3 + 1} {date.Year}",
            _ => date.Year.ToString(Inv)
        };
    }

    /// <summary>Where the labels go along a date axis: on whole years, or on the points themselves over a short span.</summary>
    private static IEnumerable<(double X, string Label)> DateTicks(ChartSpec spec, List<double> xs, double plotWidth)
    {
        var first = Date(xs[0]);
        var last = Date(xs[^1]);
        var years = last.Year - first.Year;

        if (years >= 3)
        {
            var room = Math.Max(2, (int)(plotWidth / 42));
            var step = new[] { 1, 2, 5, 10, 20, 25, 50 }.FirstOrDefault(s => years / s + 1 <= room, 100);
            var start = first is { Month: 1, Day: 1 } ? first.Year : first.Year + 1;
            start = (int)Math.Ceiling(start / (double)step) * step;

            for (var year = start; year <= last.Year; year += step)
            {
                yield return (new DateTimeOffset(year, 1, 1, 0, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds(), year.ToString(Inv));
            }

            yield break;
        }

        var widest = xs.Max(x => TextWidth(DateLabel(spec, x), Small)) + 8;
        var every = Math.Max(1, (int)Math.Ceiling(xs.Count * widest / plotWidth));
        for (var i = 0; i < xs.Count; i += every) yield return (xs[i], DateLabel(spec, xs[i]));
    }

    /// <summary>Draws the legend as rows of colour swatches and names and returns where it ends.</summary>
    private static double Legend(StringBuilder svg, List<(string Name, string Colour)> entries, double left, double top, double room)
    {
        double x = left, y = top;

        foreach (var (name, colour) in entries)
        {
            var label = Fit(name, room - 14, Small);
            var size = 12 + TextWidth(label, Small) + 12;
            if (x > left && x + size - 12 > left + room)
            {
                x = left;
                y += 11;
            }

            svg.Append(Inv, $"<rect x=\"{x:0.##}\" y=\"{y:0.##}\" width=\"7\" height=\"7\" rx=\"1.5\" fill=\"{colour}\"/>");
            svg.Append(Text(x + 11, y + 6.3, label, Small, Ink, "start"));
            x += size;
        }

        return y + 11;
    }

    private static double? Number(object value) => value switch
    {
        null => null,
        double d => double.IsFinite(d) ? d : null,
        float f => f,
        decimal m => (double)m,
        long l => l,
        int i => i,
        IConvertible c => Convert.ToDouble(c, Inv),
        _ => null
    };

    /// <summary>A rough width for text in the report's font, good enough to lay labels out without measuring.</summary>
    private static double TextWidth(string text, double size) => (text?.Length ?? 0) * size * 0.54;

    private static string Fit(string text, double room, double size)
    {
        if (TextWidth(text, size) <= room) return text;
        var keep = Math.Max(3, (int)(room / (size * 0.54)) - 1);
        return text.Length <= keep ? text : text[..keep].TrimEnd() + "…";
    }

    private static string Rule(double x1, double y1, double x2, double y2, string colour) =>
        string.Create(Inv, $"<line x1=\"{x1:0.##}\" y1=\"{y1:0.##}\" x2=\"{x2:0.##}\" y2=\"{y2:0.##}\" stroke=\"{colour}\" stroke-width=\"0.6\"/>");

    private static string Text(double x, double y, string text, double size, string colour, string anchor, bool bold = false) =>
        string.Create(Inv, $"<text x=\"{x:0.##}\" y=\"{y:0.##}\" text-anchor=\"{anchor}\" font-family=\"{Font}\" font-size=\"{size}\"{(bold ? " font-weight=\"bold\"" : "")} fill=\"{colour}\">{Esc(text)}</text>");

    private static string Esc(string text) => SecurityElement.Escape(text ?? string.Empty);

    private static string Wrap(StringBuilder body, double width, double height) =>
        string.Create(Inv, $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{width:0.##}\" height=\"{height:0.##}\" viewBox=\"0 0 {width:0.##} {height:0.##}\">{body}</svg>");

    private static string Empty(double width) =>
        Wrap(new StringBuilder(Text(0, 10, "No data in this period.", 8, Ink2, "start")), width, 14);
}
