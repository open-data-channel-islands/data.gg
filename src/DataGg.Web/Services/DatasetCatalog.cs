using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DataGg.Core.Types;
using Newtonsoft.Json;

namespace DataGg.Web.Services;

/// <summary>A dataset and the short name it goes by in the API, e.g. "economy/gdp".</summary>
public record DatasetEntry(DataCategoryDto Category, DataSetDto DataSet, string Id)
{
    public string JsonPath => $"/api/1.0/{Id}";
    public string CsvPath => $"/api/1.0/{Id}.csv";
    public string ViewPath => $"/Developers/{Category.Stub}/{DataSet.Stub}/View";
}

/// <summary>
/// Finds datasets by their API name and reads them as JSON or CSV. Shared by the CSV addresses
/// and the MCP server so both describe the data the same way.
/// </summary>
public class DatasetCatalog
{
    private readonly CacheManager _cacheManager;

    public DatasetCatalog(CacheManager cacheManager)
    {
        _cacheManager = cacheManager;
    }

    /// <summary>Every dataset on the site, in the order the topics are listed.</summary>
    public async Task<List<DatasetEntry>> All()
    {
        var categories = await _cacheManager.DataCategories.Get();

        return categories
            .Where(c => c.ShowOnSite && !c.ComingSoon)
            .OrderBy(c => c.Name)
            .SelectMany(c => c.DataSets.Select(ds => new DatasetEntry(c, ds, IdFor(ds))))
            .Where(e => e.Id != null)
            .ToList();
    }

    public async Task<DatasetEntry> Find(string id)
    {
        id = (id ?? string.Empty).Trim().Trim('/').ToLowerInvariant();
        if (id.EndsWith(".json")) id = id[..^5];
        if (id.EndsWith(".csv")) id = id[..^4];

        return (await All()).FirstOrDefault(e => e.Id == id);
    }

    /// <summary>The dataset's rows as a JSON array, exactly as the API serves them.</summary>
    public async Task<string> Json(DatasetEntry entry)
    {
        if (!entry.DataSet.Live)
        {
            return entry.DataSet.CurrentDataJson?.Json;
        }

        var live = await _cacheManager.GetLiveDataCache();

        return entry.DataSet.Filename switch
        {
            LiveDataCache.FlightsArrivals => System.Text.Json.JsonSerializer.Serialize(live.AirportArrivals),
            LiveDataCache.FlightsDepartures => System.Text.Json.JsonSerializer.Serialize(live.AirportDepartures),
            LiveDataCache.SailingsHarbour => System.Text.Json.JsonSerializer.Serialize(live.Harbour),
            _ => null
        };
    }

    public async Task<string> Csv(DatasetEntry entry)
    {
        var json = await Json(entry);
        return json == null ? null : Csv(JsonConvert.DeserializeObject<DataTable>(json));
    }

    public static string Csv(DataTable table)
    {
        var csv = new StringBuilder();
        csv.AppendLine(string.Join(",", table.Columns.Cast<DataColumn>().Select(c => CsvField(c.ColumnName))));

        foreach (DataRow row in table.Rows)
        {
            csv.AppendLine(string.Join(",", row.ItemArray.Select(CsvField)));
        }

        return csv.ToString();
    }

    private static string CsvField(object value)
    {
        var text = value switch
        {
            null or DBNull => string.Empty,
            DateTime d => d.TimeOfDay == TimeSpan.Zero ? d.ToString("yyyy-MM-dd") : d.ToString("s"),
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString()
        };

        return text.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? $"\"{text.Replace("\"", "\"\"")}\"" : text;
    }

    /// <summary>The API name: the data file's path without ".json", or the fixed names of the live boards.</summary>
    private static string IdFor(DataGg.Core.Types.DataSet dataSet)
    {
        if (dataSet.Live)
        {
            return dataSet.Filename switch
            {
                LiveDataCache.FlightsArrivals => "flights/arrivals",
                LiveDataCache.FlightsDepartures => "flights/departures",
                LiveDataCache.SailingsHarbour => "sailings/harbour",
                _ => null
            };
        }

        return dataSet.Filename != null && dataSet.Filename.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
            ? dataSet.Filename[..^5].ToLowerInvariant()
            : null;
    }
}
