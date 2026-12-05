using System;
using System.ComponentModel;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using DataGg.Web.Charts;
using DataGg.Web.Services;
using ModelContextProtocol.Server;

namespace DataGg.Web.Mcp;

/// <summary>
/// The tools data.gg offers to AI assistants over the Model Context Protocol, at /mcp.
/// They only read: the same public data as the JSON API, described so an assistant can find
/// the right dataset and quote it with its source and date.
/// </summary>
[McpServerToolType]
public class DataGgTools
{
    /// <summary>The most rows one call returns, so a long dataset cannot swamp a conversation.</summary>
    private const int MaxRows = 500;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        // plain "+" and "£" rather than escape codes, which only cost an assistant effort to read
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly DatasetCatalog _datasets;
    private readonly CacheManager _cacheManager;

    public DataGgTools(DatasetCatalog datasets, CacheManager cacheManager)
    {
        _datasets = datasets;
        _cacheManager = cacheManager;
    }

    [McpServerTool(Name = "list_datasets", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Lists the Guernsey (Channel Islands) open datasets on data.gg: population, housing, prices, earnings, health, tourism, elections, crime, weather, energy, transport and more. Returns each dataset's id, what it covers, its unit, notes, original source, when it was last updated and the last date the data covers. Use the id with get_dataset.")]
    public async Task<string> ListDatasets(
        [Description("Only datasets in this topic, e.g. \"Population\" or \"Housing\". Leave out for every topic.")] string topic = null,
        [Description("Only datasets whose name, topic or description contains this text, e.g. \"rent\" or \"unemployed\".")] string search = null)
    {
        var entries = await _datasets.All();

        if (!string.IsNullOrWhiteSpace(topic))
        {
            entries = entries.Where(e => e.Category.Name.Contains(topic, StringComparison.OrdinalIgnoreCase)
                                         || e.Category.Stub.Contains(topic, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var words = search.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            entries = entries.Where(e =>
            {
                var text = $"{e.Category.Name} {e.DataSet.Name} {e.DataSet.Desc} {e.DataSet.Notes} {e.Id}";
                // from the start of a word, so "rent" finds "rents" but not "current"
                return words.All(w => System.Text.RegularExpressions.Regex.IsMatch(text, @"\b" + System.Text.RegularExpressions.Regex.Escape(w),
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase));
            }).ToList();
        }

        var result = new JsonArray();
        foreach (var e in entries)
        {
            result.Add(Describe(e));
        }

        return new JsonObject
        {
            ["count"] = entries.Count,
            ["datasets"] = result
        }.ToJsonString(JsonOptions);
    }

    [McpServerTool(Name = "get_dataset", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Returns the rows of one data.gg dataset, with its unit, notes, source and dates. Rows are in the order published, usually oldest first. Long datasets return only the latest rows unless a smaller number is asked for. Always tell the user the period the figures cover and that the data comes from data.gg and the named source.")]
    public async Task<string> GetDataset(
        [Description("The dataset id from list_datasets, e.g. \"population/population\" or \"houses/local_prices\".")] string id,
        [Description("Return only this many of the latest rows. Leave out for as many as allowed.")] int lastRows = 0)
    {
        var entry = await _datasets.Find(id);

        if (entry == null)
        {
            return new JsonObject { ["error"] = $"There is no dataset called \"{id}\". Call list_datasets to see the ids." }.ToJsonString(JsonOptions);
        }

        var json = await _datasets.Json(entry);

        if (json == null || JsonNode.Parse(json) is not JsonArray rows)
        {
            return new JsonObject { ["error"] = "This dataset has no data at the moment." }.ToJsonString(JsonOptions);
        }

        var total = rows.Count;
        var take = lastRows > 0 ? Math.Min(lastRows, MaxRows) : MaxRows;
        var kept = new JsonArray();

        foreach (var row in rows.Skip(Math.Max(0, total - take)))
        {
            kept.Add(row?.DeepClone());
        }

        var result = Describe(entry);
        result["totalRows"] = total;
        result["rowsReturned"] = kept.Count;
        if (kept.Count < total)
        {
            result["note"] = $"Only the latest {kept.Count} of {total} rows are shown. The full dataset is at {Seo.Site}{entry.CsvPath}";
        }
        result["rows"] = kept;

        return result.ToJsonString(JsonOptions);
    }

    [McpServerTool(Name = "get_headline_figures", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Returns Guernsey's headline figures from data.gg: the latest value of each (population, house prices, inflation, employment, visitors and so on), the period it is for, and how it has changed over the last year of data. A quick way to answer \"what is Guernsey's ...\" questions.")]
    public async Task<string> GetHeadlineFigures(
        [Description("Only figures whose name or topic contains this text, e.g. \"house\" or \"population\". Leave out for all of them.")] string search = null)
    {
        var figures = Embeds.Figures(await _cacheManager.DataCache.Get(), DateTime.UtcNow);

        if (!string.IsNullOrWhiteSpace(search))
        {
            figures = figures.Where(f => f.Fact.Label.Contains(search, StringComparison.OrdinalIgnoreCase)
                                         || f.Fact.Topic.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        var result = new JsonArray();
        foreach (var f in figures)
        {
            result.Add(new JsonObject
            {
                ["id"] = f.Id,
                ["topic"] = f.Fact.Topic,
                ["figure"] = f.Fact.Label,
                ["value"] = f.Fact.EndValue,
                ["period"] = f.Fact.EndPeriod,
                ["change"] = f.Fact.Change,
                ["percentChange"] = f.Fact.PercentText,
                ["comparedWith"] = f.Fact.StartPeriod,
                ["previousValue"] = f.Fact.StartValue,
                ["chart"] = f.Fact.Url == null ? null : Seo.Site + f.Fact.Url
            });
        }

        return new JsonObject { ["count"] = figures.Count, ["figures"] = result }.ToJsonString(JsonOptions);
    }

    private static JsonObject Describe(DatasetEntry e) => new()
    {
        ["id"] = e.Id,
        ["topic"] = e.Category.Name,
        ["name"] = e.DataSet.Name,
        ["description"] = e.DataSet.Desc,
        ["unit"] = e.DataSet.Unit,
        ["notes"] = e.DataSet.Notes,
        ["originalSource"] = e.DataSet.Source,
        ["live"] = e.DataSet.Live,
        ["archived"] = e.DataSet.Stale != null,
        ["updated"] = e.DataSet.CurrentDataJson?.Stamp.ToString("yyyy-MM-dd"),
        ["dataTo"] = e.DataSet.CurrentDataJson?.DataTo?.ToString("yyyy-MM-dd"),
        ["json"] = Seo.Site + e.JsonPath,
        ["csv"] = Seo.Site + e.CsvPath,
        ["page"] = Seo.Site + e.ViewPath
    };
}
