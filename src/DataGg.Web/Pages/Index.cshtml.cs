using DataGg.Core.Types;
using DataGg.Web.Charts;
using System;
using DataGg.Web.Models;
using DataGg.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DataGg.Web.Pages;

public class IndexModel : PageModel
{
    private readonly CacheManager _cacheManager;
    private readonly NewsService _news;
    public (DataCategoryDto Category, DataSetDto DataSet)[] LastUpdated { get; set; } = [];
    public List<HeadlineStat> Headlines { get; set; } = [];

    /// <summary>How many datasets the site publishes, for the line above the headline.</summary>
    public int DatasetCount { get; set; }

    /// <summary>One quiz question that stays the same all day.</summary>
    public QuizQuestion Daily { get; set; }

    /// <summary>The newest news articles, newest first.</summary>
    public List<NewsArticle> News { get; set; } = [];

    private const int NewsCount = 3;

    public IndexModel(CacheManager cacheManager, NewsService news)
    {
        _cacheManager = cacheManager;
        _news = news;
    }

    public async Task OnGetAsync()
    {
        News = _news.Articles.Take(NewsCount).ToList();

        if (_cacheManager.DataCategories.IsCached)
        {
            DatasetCount = (await _cacheManager.DataCategories.Get())
                .Where(dc => dc.ShowOnSite && !dc.ComingSoon)
                .Sum(dc => dc.DataSets.Length);

            LastUpdated = (await _cacheManager.DataCategories.Get())
                .SelectMany(dc => dc.DataSets.Select(ds => (Category: dc, DataSet: ds)))
                .Where(x => x.DataSet.CurrentDataJson is not null)
                .OrderByDescending(x => x.DataSet.CurrentDataJson.Stamp)
                .Take(8)
                .ToArray();
        }

        if (_cacheManager.DataCache.IsCached)
        {
            Headlines = HeadlineStats.Build(await _cacheManager.DataCache.Get());
            Daily = Quiz.OfTheDay(await _cacheManager.DataCache.Get(), DateTime.UtcNow);
        }
    }
}
