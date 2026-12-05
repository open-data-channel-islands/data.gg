using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using DataGg.Core.Types;

namespace DataGg.Web.Charts;

/// <summary>A figure that can be shown on another website as a number widget.</summary>
public record EmbedFigure(string Id, Fact Fact);

/// <summary>
/// What other websites can embed: any chart in the <see cref="ChartCatalog"/> by name, and every
/// figure on the Facts page as a number widget, named for its label ("Population" is "population").
/// </summary>
public static partial class Embeds
{
    /// <summary>The one line a website pastes in to show a chart or a figure.</summary>
    public static string Snippet(string kind, string id) =>
        $"<script src=\"{Seo.Site}/embed.js\" data-{kind}=\"{id}\"></script>";

    public static string FigureId(string label) =>
        NotLettersOrDigits().Replace(label.ToLowerInvariant().Replace("£", "pounds").Replace("₂", "2"), "-").Trim('-');

    /// <summary>Every figure with its latest value and its change over the last year of data, leaving out any whose data has gone stale.</summary>
    public static List<EmbedFigure> Figures(DataCache data, DateTime today) =>
        Facts.Build(data, new FactRange { Years = 1 }, today)
            .Where(f => !f.Stale)
            .Select(f => new EmbedFigure(FigureId(f.Label), f))
            .GroupBy(f => f.Id)
            .Select(g => g.First())
            .ToList();

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NotLettersOrDigits();
}
