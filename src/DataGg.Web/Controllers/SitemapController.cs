using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using DataGg.Web.Charts;
using DataGg.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace DataGg.Web.Controllers;

/// <summary>Lists every page worth indexing for search engines, with when its data last changed.</summary>
[ApiExplorerSettings(IgnoreApi = true)]
public class SitemapController : ControllerBase
{
    private static readonly XNamespace Ns = "http://www.sitemaps.org/schemas/sitemap/0.9";

    private static readonly string[] StaticPages =
        ["/Report", "/Developers/Start", "/Developers/Embed", "/Developers/Mcp", "/Maps", "/Santa", "/Apps", "/About", "/Help", "/Privacy"];

    private readonly CacheManager _cacheManager;
    private readonly NewsService _news;

    public SitemapController(CacheManager cacheManager, NewsService news)
    {
        _cacheManager = cacheManager;
        _news = news;
    }

    [HttpGet("/sitemap.xml")]
    [ResponseCache(Duration = 3600)]
    public async Task<IActionResult> Get()
    {
        var categories = await _cacheManager.DataCategories.Get();

        // when each topic's data last changed; live datasets have no stored version
        var changed = categories.ToDictionary(
            c => c.Stub,
            c => c.DataSets.Select(ds => ds.CurrentDataJson?.Stamp).Max());

        var latest = changed.Values.Max();

        var urls = new List<XElement>
        {
            Entry("/", latest),
            Entry("/Charts", latest),
            Entry("/Facts", latest),
            Entry("/Outlook", latest),
            Entry("/Quiz", latest),
            Entry("/Flights", null),
            Entry("/Sailings", null),
            Entry("/Developers", latest)
        };

        urls.AddRange(categories.Where(c => ChartPages.Find(c.Stub) != null).Select(c => Entry($"/Charts/{c.Stub}", changed[c.Stub])));
        urls.AddRange(categories.Select(c => Entry($"/Developers/{c.Stub}", changed[c.Stub])));
        urls.Add(Entry("/News", _news.Articles.Select(a => (DateTime?)a.Date).Max()));
        urls.AddRange(_news.Articles.Select(a => Entry($"/News/{a.Slug}", a.Date)));
        urls.AddRange(StaticPages.Select(page => Entry(page, null)));

        var document = new XDocument(new XDeclaration("1.0", "utf-8", null), new XElement(Ns + "urlset", urls));

        return Content(document.Declaration + Environment.NewLine + document, "application/xml", Encoding.UTF8);
    }

    private static XElement Entry(string path, DateTime? lastModified)
    {
        var url = new XElement(Ns + "url", new XElement(Ns + "loc", Seo.Site + path));

        if (lastModified != null)
        {
            url.Add(new XElement(Ns + "lastmod", lastModified.Value.ToString("yyyy-MM-dd")));
        }

        return url;
    }
}
