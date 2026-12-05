using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DataGg.Core.Types;
using DataGg.Web.Charts;
using DataGg.Web.Models;
using DataGg.Web.Reports;
using DataGg.Web.Services;

namespace DataGg.Web.Pages;

/// <summary>The picker for the PDF report: topics, the datasets in each, what to show and which years. Everything starts ticked.</summary>
public class ReportPageModel : BreadcrumPageModel
{
    public record TopicChoice(DataCategoryDto Category, List<DatasetChoice> Datasets);

    public record DatasetChoice(DatasetEntry Entry, bool Chosen);

    private readonly ReportBuilder _builder;
    private readonly CacheManager _cacheManager;

    public ReportPageModel(ReportBuilder builder, CacheManager cacheManager)
    {
        _builder = builder;
        _cacheManager = cacheManager;
        Breadcrums.Add(new Breadcrum("PDF report", string.Empty));
    }

    public List<TopicChoice> Topics { get; private set; } = [];
    public ReportRequest Choice { get; private set; }
    public int FirstYear { get; private set; }
    public int LastYear { get; private set; }

    public async Task OnGet()
    {
        // the same ?t= and ?d= as the PDF itself, so a link can open the picker with a topic already chosen
        Choice = ReportRequest.Parse(Request.Query);

        Topics = (await _builder.Available())
            .GroupBy(e => e.Category.Stub)
            .Select(g => new TopicChoice(g.First().Category, g.Select(e => new DatasetChoice(e,
                Choice.Everything || Choice.Topics.Contains(e.Category.Stub) || Choice.Datasets.Contains(e.Id))).ToList()))
            .ToList();

        (FirstYear, LastYear) = Facts.YearSpan(await _cacheManager.DataCache.Get());
        LastYear = Math.Max(LastYear, DateTime.UtcNow.Year);
    }
}
