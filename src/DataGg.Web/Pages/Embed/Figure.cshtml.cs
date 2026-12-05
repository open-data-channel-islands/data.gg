using System;
using System.Linq;
using System.Threading.Tasks;
using DataGg.Web.Charts;
using DataGg.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DataGg.Web.Pages.Embed;

/// <summary>One figure as a number widget, for showing in a frame on another website: /Embed/Figure/population</summary>
public class FigureModel : PageModel
{
    private readonly CacheManager _cacheManager;

    public FigureModel(CacheManager cacheManager)
    {
        _cacheManager = cacheManager;
    }

    public EmbedFigure Figure { get; private set; }

    public async Task<IActionResult> OnGetAsync(string id)
    {
        Figure = Embeds.Figures(await _cacheManager.DataCache.Get(), DateTime.UtcNow)
            .FirstOrDefault(f => f.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

        return Figure == null ? NotFound() : Page();
    }
}
