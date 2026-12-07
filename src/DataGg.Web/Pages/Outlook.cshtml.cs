using System.Collections.Generic;
using System.Threading.Tasks;
using DataGg.Web.Charts;
using DataGg.Web.Models;
using DataGg.Web.Services;

namespace DataGg.Web.Pages
{
    /// <summary>Where the published figures would lead if their trends carried on. See <see cref="Outlook"/>.</summary>
    public class OutlookModel : BreadcrumPageModel
    {
        private readonly CacheManager _cacheManager;

        public OutlookModel(CacheManager cacheManager)
        {
            _cacheManager = cacheManager;
            Breadcrums.Add(new Breadcrum("Outlook", string.Empty));
        }

        public bool HasData { get; private set; }
        public List<OutlookItem> Items { get; private set; } = [];

        public async Task OnGetAsync()
        {
            if (!_cacheManager.DataCache.IsCached)
            {
                return;
            }

            Items = Outlook.Build(await _cacheManager.DataCache.Get());
            HasData = true;
        }
    }
}
