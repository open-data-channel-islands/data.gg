using System;
using System.Threading.Tasks;
using DataGg.Web.Charts;
using DataGg.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DataGg.Web.Pages.Embed;

/// <summary>One chart on its own, for showing in a frame on another website: /Embed/Chart/population-age-bands</summary>
public class ChartModel : PageModel
{
    private readonly CacheManager _cacheManager;

    public ChartModel(CacheManager cacheManager)
    {
        _cacheManager = cacheManager;
    }

    public string Name { get; private set; }
    public string Title { get; private set; }

    public async Task<IActionResult> OnGetAsync(string name)
    {
        if (!ChartCatalog.Has(name))
        {
            return NotFound();
        }

        Name = name.ToLowerInvariant();

        try
        {
            Title = ChartCatalog.Build(Name, await _cacheManager.DataCache.Get()).Title;
        }
        catch (Exception)
        {
            // the chart component says so on the page
            Title = "Chart";
        }

        return Page();
    }
}
