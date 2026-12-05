using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DataGg.Web.Charts;
using DataGg.Web.Models;
using DataGg.Web.Services;

namespace DataGg.Web.Pages.Developers;

/// <summary>How to show a data.gg chart or figure on another website, with every figure's code.</summary>
public class EmbedModel : BreadcrumPageModel
{
    public const string ExampleChart = "population-age-bands";
    public const string ExampleFigure = "population";

    private readonly CacheManager _cacheManager;

    public EmbedModel(CacheManager cacheManager)
    {
        _cacheManager = cacheManager;
        Breadcrums.Add(new Breadcrum("Developers", "/Developers"));
        Breadcrums.Add(new Breadcrum("Embed", string.Empty));
    }

    public List<EmbedFigure> Figures { get; private set; } = [];

    public async Task OnGetAsync()
    {
        if (_cacheManager.DataCache.IsCached)
        {
            Figures = Embeds.Figures(await _cacheManager.DataCache.Get(), DateTime.UtcNow);
        }
    }
}
