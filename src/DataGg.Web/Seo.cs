using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using DataGg.Core.Types;
using DataGg.Web.Charts;
using DataGg.Web.Models;

namespace DataGg.Web;

/// <summary>
/// What search engines and link previews are told about each page: titles, descriptions, canonical
/// addresses and schema.org markup. Pages pass these to the layout through ViewData using the keys below.
/// </summary>
public static class Seo
{
    /// <summary>The public address of the site, used for canonical links, the sitemap and share previews.</summary>
    public const string Site = "https://data.gg";

    public const string DefaultDescription =
        "Free, open data about Guernsey: charts, facts and a JSON and CSV API covering population, housing, inflation, crime, earnings and more.";

    /// <summary>ViewData key: the whole &lt;title&gt;, when it should say more than the page heading.</summary>
    public const string TitleKey = "SeoTitle";

    /// <summary>ViewData key: the meta description.</summary>
    public const string DescriptionKey = "Description";

    /// <summary>ViewData key: the page's canonical path, such as /Charts/Housing.</summary>
    public const string CanonicalKey = "Canonical";

    /// <summary>ViewData key: the robots meta value, for pages that should stay out of search results.</summary>
    public const string RobotsKey = "Robots";

    public const string NoIndex = "noindex, follow";

    /// <summary>What people search for when they want each topic, keyed by the topic's URL stub.</summary>
    private static readonly Dictionary<string, string> TopicPhrases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Buses"] = "Guernsey bus passenger numbers",
        ["Crime"] = "Guernsey crime statistics",
        ["Earnings"] = "Guernsey earnings and wages",
        ["Economy"] = "Guernsey GDP, companies and freight statistics",
        ["Education"] = "Guernsey GCSE, A level and education statistics",
        ["Emissions"] = "Guernsey greenhouse gas emissions",
        ["Employment"] = "Guernsey employment statistics",
        ["Energy"] = "Guernsey electricity, gas and energy statistics",
        ["Environment"] = "Guernsey air quality, Asian hornet and farming statistics",
        ["Finance"] = "Guernsey finance sector statistics",
        ["FireAndRescue"] = "Guernsey Fire and Rescue statistics",
        ["Flights"] = "Guernsey Airport arrivals and departures",
        ["Fishing"] = "Guernsey fish and shellfish catches",
        ["GovernmentSpending"] = "Guernsey government spending",
        ["Health"] = "Guernsey health statistics",
        ["Housing"] = "Guernsey house prices and housing statistics",
        ["Inflation"] = "Guernsey inflation, RPI and RPIX",
        ["OverseasAid"] = "Guernsey overseas aid spending",
        ["Population"] = "Guernsey population statistics",
        ["Sailings"] = "Guernsey ferry sailings and cruise ship statistics",
        ["Tourism"] = "Guernsey tourism and visitor statistics",
        ["Traffic"] = "Guernsey road collisions and traffic offences",
        ["Transport"] = "Guernsey registered vehicles",
        ["Waste"] = "Guernsey waste and recycling statistics",
        ["Water"] = "Guernsey water consumption and quality",
        ["Weather"] = "Guernsey weather records"
    };

    /// <summary>The search phrase for a topic, such as "Guernsey house prices and housing statistics".</summary>
    public static string TopicPhrase(string stub, string name) =>
        stub != null && TopicPhrases.TryGetValue(stub, out var phrase) ? phrase : $"Guernsey {name} data";

    public static string ChartsTitle(string stub, string name) => $"{TopicPhrase(stub, name)} in charts - data.gg";

    public static string ApiTitle(string stub, string name) => $"{TopicPhrase(stub, name)}: JSON and CSV data - data.gg";

    /// <summary>A description of a topic's chart page built from the headings of its charts.</summary>
    public static string ChartsDescription(string stub, ChartPage page)
    {
        var lead = $"{TopicPhrase(stub, page.Title)} in charts";
        var headings = string.Join(", ", page.Sections.Select(s => LowerFirst(s.Heading)));

        var text = $"{lead}: {headings}.";
        const string tail = " Free to view and download as CSV or JSON.";

        return text.Length + tail.Length <= 165 ? text + tail : Shorten(text, 165);
    }

    public static string ApiDescription(DataCategoryDto category)
    {
        var names = string.Join(", ", category.DataSets.Select(ds => ds.Name));

        return Shorten($"{TopicPhrase(category.Stub, category.Name)} as open data: {names}. Free JSON API and CSV downloads.", 165);
    }

    /// <summary>Cuts text at a word boundary so it fits a search result snippet.</summary>
    public static string Shorten(string text, int max)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= max)
        {
            return text;
        }

        var cut = text.LastIndexOf(' ', max - 1);

        return text[..(cut > 0 ? cut : max - 1)].TrimEnd(',', ';', ':', '.', ' ') + "…";
    }

    /// <summary>Lower-cases a leading capital unless the word is an acronym such as GCSE or RPI.</summary>
    private static string LowerFirst(string text) =>
        text.Length > 1 && char.IsUpper(text[0]) && !char.IsUpper(text[1]) && text[1] != ' '
            ? char.ToLowerInvariant(text[0]) + text[1..]
            : text;

    /// <summary>schema.org BreadcrumbList markup for a page's breadcrumb trail.</summary>
    public static string BreadcrumbJson(IReadOnlyList<Breadcrum> breadcrumbs) => Json(new Dictionary<string, object>
    {
        ["@context"] = "https://schema.org",
        ["@type"] = "BreadcrumbList",
        ["itemListElement"] = breadcrumbs.Select((b, i) => new Dictionary<string, object>
        {
            ["@type"] = "ListItem",
            ["position"] = i + 1,
            ["name"] = b.Name,
            ["item"] = Site + b.Url
        }).ToArray()
    });

    /// <summary>
    /// schema.org Dataset markup for every dataset in a topic, which is what Google Dataset Search reads.
    /// <paramref name="jsonUrl"/> gives a dataset's API path, or null when it has none.
    /// </summary>
    public static string DatasetsJson(DataCategoryDto category, Func<DataSetDto, string> jsonUrl) =>
        Json(category.DataSets.Select(ds => Dataset(category, ds, jsonUrl(ds))).ToArray());

    private static Dictionary<string, object> Dataset(DataCategoryDto category, DataSetDto dataSet, string jsonUrl)
    {
        var viewUrl = $"{Site}/Developers/{category.Stub}/{dataSet.Stub}/View";
        var summary = string.IsNullOrWhiteSpace(dataSet.Desc) ? dataSet.Name : dataSet.Desc.Trim().TrimEnd('.');

        var distribution = new List<Dictionary<string, object>>
        {
            new()
            {
                ["@type"] = "DataDownload",
                ["encodingFormat"] = "text/csv",
                ["contentUrl"] = $"{viewUrl}?handler=Csv"
            }
        };

        if (jsonUrl != null)
        {
            distribution.Add(new()
            {
                ["@type"] = "DataDownload",
                ["encodingFormat"] = "application/json",
                ["contentUrl"] = Site + jsonUrl
            });
        }

        var markup = new Dictionary<string, object>
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "Dataset",
            ["name"] = $"Guernsey {category.Name}: {dataSet.Name}",
            ["description"] = $"{summary}. Part of the {category.Name} data for the Bailiwick of Guernsey on data.gg, " +
                              "free to use as JSON or CSV.",
            ["url"] = viewUrl,
            ["isAccessibleForFree"] = true,
            ["spatialCoverage"] = new Dictionary<string, object> { ["@type"] = "Place", ["name"] = "Guernsey" },
            ["includedInDataCatalog"] = new Dictionary<string, object>
            {
                ["@type"] = "DataCatalog",
                ["name"] = "data.gg",
                ["url"] = Site
            },
            ["distribution"] = distribution
        };

        if (Uri.TryCreate(dataSet.Source, UriKind.Absolute, out var source))
        {
            markup["isBasedOn"] = source.ToString();
        }

        if (!dataSet.Live && dataSet.CurrentDataJson != null)
        {
            markup["dateModified"] = dataSet.CurrentDataJson.Stamp.ToString("yyyy-MM-dd");
        }

        if (!string.IsNullOrWhiteSpace(dataSet.Unit))
        {
            markup["variableMeasured"] = dataSet.Unit;
        }

        return markup;
    }

    // The default encoder escapes <, > and &, so the result is safe inside a script element.
    private static string Json(object value) => JsonSerializer.Serialize(value);
}
