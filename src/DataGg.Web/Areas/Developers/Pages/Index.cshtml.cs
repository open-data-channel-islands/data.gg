using System;
using System.Linq;
using System.Threading.Tasks;
using DataGg.Core.Types;
using DataGg.Web.Models;
using DataGg.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace DataGg.Web.Areas.Developers.Pages;

public class IndexModel : BreadcrumPageModel
{
    private readonly CacheManager _cacheManager;

    public DataCategoryDto DataCategory { get; set; }
    public IndexModel(CacheManager cacheManager)
    {
        Breadcrums.Add(new Breadcrum("Developers", "/Developers"));
        _cacheManager = cacheManager;
    }

    public async Task<IActionResult> OnGetAsync(string stub)
    {
        var dataCategories = await _cacheManager.DataCategories.Get();

        DataCategory = dataCategories
            .FirstOrDefault(dc => dc.Stub.Equals(stub, StringComparison.OrdinalIgnoreCase));

        if (DataCategory == null)
        {
            return NotFound();
        }

        Breadcrums.Add(new Breadcrum(DataCategory.Name, $"/Developers/{DataCategory.Stub}"));

        return Page();
    }

}