using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DataGg.Web.Charts;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace DataGg.Web.Reports;

/// <summary>Lays a <see cref="ReportModel"/> out as a PDF in the site's colours: a cover, a contents page, then a section per topic.</summary>
public static class ReportDocument
{
    // the brand book palette, as in wwwroot/css/site.css: paper, ink, Harbour for links, and gold as the one highlight
    private const string Brand = "#111111";
    private const string Accent = "#1c6e8c";
    private const string AccentSoft = "#e8f1f4";
    private const string Gold = "#f2c230";
    private const string Ink = "#111111";
    private const string Ink2 = "#5c5c5c";
    private const string Rule = "#e7e7e7";

    private const float Margin = 40;
    private const float ContentWidth = 595 - Margin * 2;
    private const float TableSize = 7;

    private static readonly CultureInfo Gb = CultureInfo.GetCultureInfo("en-GB");

    static ReportDocument()
    {
        // QuestPDF's Community licence: free for individuals and organisations with under USD 1 million
        // of yearly revenue. See LICENSE.md in the QuestPDF package before changing who runs this.
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.ThrowOnMissingTextGlyphs = false;
    }

    /// <summary>
    /// Lets a long unbroken value, such as a web address, wrap inside a table cell by adding invisible break points
    /// after its slashes, dots and dashes. Without them a cell wider than its column stops the whole document laying out.
    /// </summary>
    private static string Breakable(string text) =>
        string.IsNullOrEmpty(text) || text.Length < 18 || text.Contains(' ')
            ? text
            : System.Text.RegularExpressions.Regex.Replace(text, @"([/._\-?=&])", "$1​");

    public static byte[] Generate(ReportModel model)
    {
        return Document.Create(document =>
        {
            document.Page(page => Cover(page, model));

            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(Margin);
                page.DefaultTextStyle(t => t.FontSize(9).FontColor(Ink).LineHeight(1.25f));

                page.Header().PaddingBottom(14).BorderBottom(0.75f).BorderColor(Rule).PaddingBottom(6).Row(row =>
                {
                    row.AutoItem().Hyperlink(Seo.Site).Element(c => Logo(c, 12, Ink));
                    row.RelativeItem().AlignRight().AlignBottom().Text(model.Title).FontSize(7.5f).FontColor(Ink2);
                });

                page.Footer().PaddingTop(10).Row(row =>
                {
                    row.RelativeItem().Text($"Guernsey open data from data.gg. Made on {model.Generated.ToString("d MMMM yyyy", Gb)}.").FontSize(7.5f).FontColor(Ink2);
                    row.AutoItem().Text(t =>
                    {
                        t.DefaultTextStyle(s => s.FontSize(7.5f).FontColor(Ink2));
                        t.Span("Page ");
                        t.CurrentPageNumber();
                        t.Span(" of ");
                        t.TotalPages();
                    });
                });

                page.Content().Column(column =>
                {
                    if (model.Topics.Count > 1)
                    {
                        column.Item().Element(c => Contents(c, model));
                        column.Item().PageBreak();
                    }

                    for (var i = 0; i < model.Topics.Count; i++)
                    {
                        if (i > 0) column.Item().PageBreak();
                        var topic = model.Topics[i];
                        column.Item().Section(Anchor(topic)).Element(c => Topic(c, topic, model));
                    }
                });
            });
        })
        .WithMetadata(new DocumentMetadata
        {
            Title = $"{model.Title} - data.gg",
            Author = "data.gg",
            Subject = model.Subtitle,
            Creator = "data.gg",
            Language = "en-GB",
            CreationDate = model.Generated
        })
        .GeneratePdf();
    }

    // ---------- cover and contents ----------

    private static void Cover(PageDescriptor page, ReportModel model)
    {
        page.Size(PageSizes.A4);
        page.Margin(0);
        page.PageColor(Colors.White);
        page.DefaultTextStyle(t => t.FontColor(Ink).FontSize(11));

        page.Content().Padding(56).Column(column =>
        {
            column.Item().Element(c => Logo(c, 30, Ink));

            // the one gold thing on the page
            column.Item().PaddingTop(210).Width(22).Height(22).Background(Gold).Border(2).BorderColor(Ink);
            column.Item().PaddingTop(18).Text(model.Title).ExtraBold().FontSize(44).LineHeight(1f);
            column.Item().PaddingTop(12).Text(model.Subtitle).FontSize(14);

            column.Item().PaddingTop(28).Text(t =>
            {
                t.DefaultTextStyle(s => s.FontSize(11).LineHeight(1.5f));
                t.Line($"Contains: {Parts(model.Request)}");
                t.Line($"Period: {Period(model.Request)}");
                t.Span($"Made on {model.Generated.ToString("d MMMM yyyy", Gb)}");
            });
        });

        page.Footer().Padding(56).Text(t =>
        {
            t.DefaultTextStyle(s => s.FontSize(9).LineHeight(1.4f));
            t.Line("Every figure in this report comes from the public source named beside it. data.gg gathers the figures; it does not own them.");
            t.Span("The latest data, charts and downloads are at ");
            t.Hyperlink("data.gg", Seo.Site).Bold();
            t.Span(".");
        });
    }

    /// <summary>The name with a gold pixel for the full stop, as in the logo. The logo typeface itself is not embedded.</summary>
    private static void Logo(IContainer container, float size, string colour)
    {
        container.Row(row =>
        {
            row.AutoItem().Text("data").ExtraBold().FontSize(size).FontColor(colour);
            row.AutoItem().AlignBottom().PaddingHorizontal(size * 0.08f).PaddingBottom(size * 0.2f)
                .Width(size * 0.3f).Height(size * 0.3f).Background(Gold).Border(size * 0.05f).BorderColor(colour);
            row.AutoItem().Text("gg").ExtraBold().FontSize(size).FontColor(colour);
        });
    }

    private static string Parts(ReportRequest request)
    {
        var parts = new List<string>();
        if (request.Figures) parts.Add("headline figures");
        if (request.Charts) parts.Add("charts");
        if (request.Tables) parts.Add("data tables");

        return parts.Count switch
        {
            0 => "dataset descriptions",
            1 => parts[0],
            _ => string.Join(", ", parts.Take(parts.Count - 1)) + " and " + parts[^1]
        };
    }

    private static string Period(ReportRequest request)
    {
        if (!request.HasPeriod) return "all years published";
        if (request.From == request.To) return $"{request.From}";
        return $"{(request.From == null ? "the start" : request.From)} to {(request.To == null ? "the latest data" : request.To)}";
    }

    private static void Contents(IContainer container, ReportModel model)
    {
        container.Column(column =>
        {
            column.Item().Text("Contents").Bold().FontSize(20);
            column.Item().PaddingTop(6).PaddingBottom(10).Width(40).Height(3).Background(Gold);

            foreach (var topic in model.Topics)
            {
                column.Item().SectionLink(Anchor(topic)).BorderBottom(0.5f).BorderColor(Rule).PaddingVertical(5).Row(row =>
                {
                    row.RelativeItem().Text(t =>
                    {
                        t.Span(topic.Category.Name).FontSize(10.5f).FontColor(Accent);
                        t.Span($"   {Count(topic.Datasets.Count, "dataset")}").FontSize(8).FontColor(Ink2);
                    });
                    row.ConstantItem(40).AlignRight().Text(t => t.BeginPageNumberOfSection(Anchor(topic)).FontColor(Ink2));
                });
            }
        });
    }

    private static string Anchor(ReportTopic topic) => "topic-" + topic.Category.Stub;

    private static string Count(int number, string noun) => $"{number} {noun}{(number == 1 ? "" : "s")}";

    // ---------- a topic ----------

    private static void Topic(IContainer container, ReportTopic topic, ReportModel model)
    {
        container.Column(column =>
        {
            column.Item().Text(topic.Category.Name).Bold().FontSize(22);
            column.Item().PaddingTop(5).Width(40).Height(3).Background(Gold);
            if (!string.IsNullOrWhiteSpace(topic.Category.Desc))
            {
                column.Item().PaddingTop(8).Text(topic.Category.Desc).FontSize(10.5f).FontColor(Ink2);
            }

            if (topic.Figures.Count > 0)
            {
                column.Item().PaddingTop(14).Element(c => Figures(c, topic.Figures));
            }

            foreach (var dataset in topic.Datasets)
            {
                column.Item().PaddingTop(22).Element(c => Dataset(c, dataset, model));
            }

            if (topic.OtherCharts.Count > 0)
            {
                column.Item().PaddingTop(22).EnsureSpace(160).Text("More charts").Bold().FontSize(13);
                foreach (var chart in topic.OtherCharts)
                {
                    column.Item().PaddingTop(12).Element(c => Chart(c, chart));
                }
            }
        });
    }

    private static void Figures(IContainer container, List<Fact> figures)
    {
        const int perRow = 3;
        const float gap = 8;

        container.Column(column =>
        {
            column.Spacing(gap);

            foreach (var chunk in figures.Chunk(perRow))
            {
                column.Item().ShowEntire().Row(row =>
                {
                    row.Spacing(gap);

                    foreach (var fact in chunk)
                    {
                        row.RelativeItem().Border(0.75f).BorderColor(Rule).Column(card =>
                        {
                            card.Item().Height(2.5f).Background(Brand);
                            card.Item().Padding(9).Column(body =>
                            {
                                body.Item().Text(fact.Label).FontSize(8).FontColor(Ink2);
                                body.Item().Text(fact.EndValue).Bold().FontSize(17);
                                body.Item().Text(t =>
                                {
                                    t.DefaultTextStyle(s => s.FontSize(7.5f).FontColor(Ink2));
                                    t.Span(fact.EndPeriod);
                                    t.Span("   ");
                                    t.Span(fact.PercentText ?? fact.Change).Bold().FontColor(Ink);
                                    t.Span($" vs {fact.StartPeriod}");
                                });

                                var points = fact.SparklinePoints();
                                if (points != null)
                                {
                                    body.Item().PaddingTop(5).Height(22).Svg(
                                        $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 100 30\" preserveAspectRatio=\"none\"><polyline points=\"{points}\" fill=\"none\" stroke=\"{Brand}\" stroke-width=\"1.2\" stroke-linejoin=\"round\" stroke-linecap=\"round\"/></svg>")
                                        .FitArea();
                                }
                            });
                        });
                    }

                    // keep the cards of a short last row the same width as the rest
                    for (var i = chunk.Length; i < perRow; i++) row.RelativeItem();
                });
            }
        });
    }

    // ---------- a dataset ----------

    private static void Dataset(IContainer container, ReportDataset dataset, ReportModel model)
    {
        var entry = dataset.Entry;
        var set = entry.DataSet;

        // a heading is never left alone at the foot of a page: it stays with its first chart, or with
        // enough room for the top of its table
        var first = dataset.Charts.FirstOrDefault(c => c.Height <= 400);

        container.EnsureSpace(210).Column(column =>
        {
            (first == null ? column.Item() : column.Item().ShowEntire()).Column(head =>
            {
                head.Item().BorderBottom(0.75f).BorderColor(Rule).PaddingBottom(4).Text(t =>
                {
                    t.Span(set.Name).Bold().FontSize(13);
                    if (set.Stale != null) t.Span("   Archive: no longer updated").FontSize(8).FontColor(Ink2);
                });

                if (!string.IsNullOrWhiteSpace(set.Desc)) head.Item().PaddingTop(5).Text(set.Desc);

                head.Item().PaddingTop(3).Text(t =>
                {
                    t.DefaultTextStyle(s => s.FontSize(8).FontColor(Ink2));

                    if (Uri.TryCreate(set.Source, UriKind.Absolute, out var source))
                    {
                        t.Span("Source: ");
                        t.Hyperlink(source.Host.Replace("www.", ""), source.ToString()).FontColor(Accent);
                        t.Span("   ");
                    }

                    if (set.CurrentDataJson?.DataTo is { } dataTo) t.Span($"Data to {dataTo.ToString("MMM yyyy", Gb)}   ");
                    if (set.CurrentDataJson?.Stamp is { } updated) t.Span($"Updated {updated.ToString("d MMM yyyy", Gb)}   ");
                    if (!string.IsNullOrWhiteSpace(set.Unit)) t.Span($"Unit: {set.Unit}   ");

                    t.Hyperlink("View on data.gg", Seo.Site + entry.ViewPath).FontColor(Accent);
                });

                if (!string.IsNullOrWhiteSpace(set.Notes))
                {
                    head.Item().PaddingTop(3).Text(set.Notes).FontSize(8).FontColor(Ink2);
                }

                if (first != null) head.Item().PaddingTop(12).Element(c => Chart(c, first));
            });

            foreach (var chart in dataset.Charts.Where(c => c != first))
            {
                column.Item().PaddingTop(12).Element(c => Chart(c, chart));
            }

            if (dataset.Table != null)
            {
                column.Item().PaddingTop(12).Element(c => Table(c, dataset.Table, model.Request));
            }
        });
    }

    private static void Chart(IContainer container, ReportChart chart)
    {
        // a chart that would not fit a page along with its heading and note cannot be kept whole, so it is scaled
        // into a fixed height instead
        const float tallest = 580;
        var fits = chart.Height <= tallest;

        (fits ? container.ShowEntire() : container).Column(column =>
        {
            column.Item().Text(t =>
            {
                t.Span(chart.Heading).Bold().FontSize(10);
                if (chart.Archived) t.Span("   Archive").FontSize(7.5f).FontColor(Ink2);
            });

            if (fits) column.Item().PaddingTop(5).Svg(chart.Svg).FitWidth();
            else column.Item().PaddingTop(5).Height(tallest).Svg(chart.Svg).FitArea();

            if (!string.IsNullOrWhiteSpace(chart.Note))
            {
                column.Item().PaddingTop(3).Text(chart.Note).FontSize(7.5f).FontColor(Ink2);
            }
        });
    }

    // ---------- a data table ----------

    private static void Table(IContainer container, ReportTable table, ReportRequest request)
    {
        container.Column(column =>
        {
            void Heading(ColumnDescriptor block) => block.Item().Text(t =>
            {
                t.Span("Data").Bold().FontSize(10);
                var rows = Count(table.Rows.Count, "row");
                t.Span(table.Rows.Count == table.AllRows ? $"   {rows}" : $"   {rows} of {table.AllRows}, for {Period(request)}").FontSize(7.5f).FontColor(Ink2);
            });

            if (table.Rows.Count == 0)
            {
                Heading(column);
                column.Item().PaddingTop(4).Text("No rows in this period.").FontColor(Ink2);
                return;
            }

            var widths = Widths(table);
            var parts = Split(widths, table.Keyed);

            foreach (var part in parts)
            {
                var isFirst = part == parts[0];

                column.Item().PaddingTop(isFirst ? 0 : 10).EnsureSpace(130).Column(block =>
                {
                    if (isFirst) Heading(block);

                    if (parts.Count > 1)
                    {
                        block.Item().PaddingTop(isFirst ? 4 : 0).Text($"Columns {table.Columns[table.Keyed && part.Length > 1 ? part[1] : part[0]]} to {table.Columns[part[^1]]}").FontSize(7.5f).FontColor(Ink2);
                    }

                    var total = part.Sum(i => widths[i]);

                    // a table of two narrow columns should not be stretched across the page
                    block.Item().PaddingTop(4).Width(Math.Min(ContentWidth, Math.Max(total * 1.3f, 150))).Table(grid =>
                    {
                        grid.ColumnsDefinition(c =>
                        {
                            foreach (var i in part) c.RelativeColumn(widths[i]);
                        });

                        grid.Header(header =>
                        {
                            foreach (var i in part)
                            {
                                var cell = header.Cell().Background(AccentSoft).BorderBottom(0.75f).BorderColor(Accent).Padding(3).AlignBottom();
                                (table.Numeric[i] ? cell.AlignRight() : cell).Text(Breakable(table.Columns[i])).Bold().FontSize(TableSize).LineHeight(1.1f);
                            }
                        });

                        foreach (var row in table.Rows)
                        {
                            foreach (var i in part)
                            {
                                var cell = grid.Cell().BorderBottom(0.5f).BorderColor(Rule).PaddingVertical(2).PaddingHorizontal(3);
                                (table.Numeric[i] ? cell.AlignRight() : cell).Text(Breakable(row[i])).FontSize(TableSize).LineHeight(1.1f);
                            }
                        }
                    });
                });
            }
        });
    }

    /// <summary>How wide each column wants to be: enough for its longest value and the longest word of its heading.</summary>
    private static float[] Widths(ReportTable table)
    {
        const float character = TableSize * 0.56f;
        const int sample = 400;

        return table.Columns.Select((name, i) =>
        {
            var heading = name.Split(' ', '-', '/').Max(w => w.Length) + 1;
            var values = table.Rows.Take(sample).Select(r => r[i].Length).DefaultIfEmpty(0).Max();
            return Math.Clamp(Math.Max(heading, values) * character + 8, 24, 120);
        }).ToArray();
    }

    /// <summary>
    /// The columns that go in each table. A dataset too wide for the page becomes several tables, each
    /// starting with the first column, when that says what the row is, so every row can still be told apart.
    /// </summary>
    private static List<int[]> Split(float[] widths, bool keyed)
    {
        if (widths.Sum() <= ContentWidth) return [Enumerable.Range(0, widths.Length).ToArray()];

        var parts = new List<int[]>();
        var current = new List<int>();
        var used = 0f;
        if (keyed)
        {
            current.Add(0);
            used = widths[0];
        }

        for (var i = keyed ? 1 : 0; i < widths.Length; i++)
        {
            if (current.Count > (keyed ? 1 : 0) && used + widths[i] > ContentWidth)
            {
                parts.Add(current.ToArray());
                current = keyed ? [0] : [];
                used = keyed ? widths[0] : 0;
            }

            current.Add(i);
            used += widths[i];
        }

        parts.Add(current.ToArray());
        return parts;
    }
}
