using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using DataGg.Web.Charts;
using DataGg.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace DataGg.Web.ViewComponents;

/// <summary>Renders any chart from the <see cref="ChartCatalog"/> by name.</summary>
public class ChartViewComponent : ViewComponent
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly CacheManager _cacheManager;

    public ChartViewComponent(CacheManager cacheManager)
    {
        _cacheManager = cacheManager;
    }

    /// <param name="embed">Draw the cut-down version that sits in a frame on another website.</param>
    public async Task<IViewComponentResult> InvokeAsync(string name, bool embed = false)
    {
        ChartSpec spec;
        try
        {
            spec = ChartCatalog.Build(name, await _cacheManager.DataCache.Get());
        }
        catch (Exception e)
        {
            // One chart's data being missing or malformed shouldn't take the whole page down.
            Serilog.Log.Error(e, "Could not build chart {Chart}", name);
            return Content("This chart could not be drawn from the current data.");
        }

        var model = new ChartViewModel
        {
            Name = name.ToLowerInvariant(),
            Spec = spec,
            Json = JsonSerializer.Serialize(spec, JsonOptions)
        };

        if (ChartPages.Locate(name) is var (stub, sectionId))
        {
            model.ShareUrl = $"/Charts/{stub}#{sectionId}";
        }

        if (_cacheManager.DataCategories.IsCached)
        {
            foreach (var category in await _cacheManager.DataCategories.Get())
            {
                foreach (var dataSet in category.DataSets.Where(ds => spec.DataFiles.Contains(ds.Filename)))
                {
                    Uri.TryCreate(dataSet.Source, UriKind.Absolute, out var sourceUri);

                    model.Sources.Add(new ChartSource
                    {
                        Name = $"{category.Name}: {dataSet.Name}",
                        SourceUrl = sourceUri?.ToString(),
                        SourceHost = sourceUri?.Host.Replace("www.", ""),
                        Updated = dataSet.CurrentDataJson?.Stamp,
                        DataTo = dataSet.CurrentDataJson?.DataTo,
                        Notes = dataSet.Notes,
                        ViewUrl = $"/Developers/{category.Stub}/{dataSet.Stub}/View",
                        JsonUrl = Url.Action($"{category.Stub}{dataSet.Stub}", "Data")
                    });
                }
            }
        }

        return View(embed ? "Embed" : "Default", model);
    }
}
