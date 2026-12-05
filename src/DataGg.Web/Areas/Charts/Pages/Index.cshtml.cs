using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DataGg.Web.Charts;
using DataGg.Web.Models;
using DataGg.Web.Services;

namespace DataGg.Web.Areas.Charts.Pages
{
    /// <summary>Every topic's chart page. What it shows comes from <see cref="ChartPages"/>.</summary>
    public class IndexModel : BreadcrumPageModel
    {
        private readonly CacheManager _cacheManager;

        public string Stub { get; private set; }
        public string Title { get; private set; }
        public ChartPage ChartPage { get; private set; }

        /// <summary>The charts whose data is still updated, in page order.</summary>
        public List<ChartSection> Current { get; private set; } = [];

        /// <summary>The charts whose data is no longer updated, shown last under their own heading.</summary>
        public List<ChartSection> Archived { get; private set; } = [];

        public IndexModel(CacheManager cacheManager)
        {
            _cacheManager = cacheManager;
            Breadcrums.Add(new Breadcrum("Charts", "/Charts"));
        }

        public async Task OnGetAsync(string stub)
        {
            ChartPage = ChartPages.Find(stub);
            Stub = ChartPages.Stub(stub) ?? stub;
            Title = ChartPage?.Title ?? stub;
            Breadcrums.Add(new Breadcrum(Title, $"/Charts/{stub}"));

            if (ChartPage == null)
            {
                return;
            }

            var archived = new HashSet<string>();
            if (_cacheManager.DataCache.IsCached && _cacheManager.DataCategories.IsCached)
            {
                archived = ChartPages.Archived(ChartPage, await _cacheManager.DataCache.Get(), await _cacheManager.DataCategories.Get());
            }

            Current = ChartPage.Sections.Where(s => !archived.Contains(s.Chart)).ToList();
            Archived = ChartPage.Sections.Where(s => archived.Contains(s.Chart)).ToList();
        }
    }
}
