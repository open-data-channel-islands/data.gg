using DataGg.Web.Charts;
using DataGg.Web.Models;

namespace DataGg.Web.Areas.Charts.Pages
{
    /// <summary>Every topic's chart page. What it shows comes from <see cref="ChartPages"/>.</summary>
    public class IndexModel : BreadcrumPageModel
    {
        public string Stub { get; private set; }
        public string Title { get; private set; }
        public ChartPage ChartPage { get; private set; }

        public IndexModel()
        {
            Breadcrums.Add(new Breadcrum("Charts", "/Charts"));
        }

        public void OnGet(string stub)
        {
            ChartPage = ChartPages.Find(stub);
            Stub = ChartPages.Stub(stub) ?? stub;
            Title = ChartPage?.Title ?? stub;
            Breadcrums.Add(new Breadcrum(Title, $"/Charts/{stub}"));
        }
    }
}
