using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DataGg.Web.Charts;
using DataGg.Web.Models;
using DataGg.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace DataGg.Web.Pages
{
    public class FactsModel : BreadcrumPageModel
    {
        /// <summary>The preset ranges, in years back from each figure's latest data. 0 means everything.</summary>
        public static readonly int[] Presets = [1, 5, 10, 0];

        private const int DefaultYears = 5;
        private const int HighlightCount = 6;

        private readonly CacheManager _cacheManager;

        public FactsModel(CacheManager cacheManager)
        {
            _cacheManager = cacheManager;
            Breadcrums.Add(new Breadcrum("Facts", string.Empty));
        }

        /// <summary>Years back from the latest data: 1, 5, 10, or 0 for all of it.</summary>
        [BindProperty(SupportsGet = true)]
        public int? Years { get; set; }

        [BindProperty(SupportsGet = true)]
        public int? From { get; set; }

        [BindProperty(SupportsGet = true)]
        public int? To { get; set; }

        public FactRange Range { get; private set; }
        public bool HasData { get; private set; }
        public int FirstYear { get; private set; }
        public int LastYear { get; private set; }

        public List<Fact> All { get; private set; } = [];
        public List<Fact> Rises { get; private set; } = [];
        public List<Fact> Falls { get; private set; } = [];
        public List<Fact> Records { get; private set; } = [];

        /// <summary>Figures left out of the highlights because their data stops too long ago.</summary>
        public int StaleCount { get; private set; }

        public IEnumerable<IGrouping<string, Fact>> ByTopic => All.GroupBy(f => f.Topic);

        public async Task OnGetAsync()
        {
            if (From != null && To != null && From > To)
            {
                (From, To) = (To, From);
            }

            Range = From != null || To != null
                ? new FactRange { From = From, To = To }
                : new FactRange { Years = (Years ?? DefaultYears) <= 0 ? null : Math.Min(Years ?? DefaultYears, 100) };

            if (!_cacheManager.DataCache.IsCached)
            {
                return;
            }

            var data = await _cacheManager.DataCache.Get();
            HasData = true;
            (FirstYear, LastYear) = Facts.YearSpan(data);

            All = Facts.Build(data, Range, DateTime.UtcNow);

            // With a preset the page is about now, so old data stays out of the highlights.
            // With chosen years the reader has asked about that period, so everything in it counts.
            var eligible = Range.IsCustom ? All : All.Where(f => !f.Stale).ToList();
            StaleCount = All.Count - eligible.Count;

            Rises = eligible.Where(f => f.BigRise).OrderByDescending(Rank).Take(HighlightCount).ToList();
            Falls = eligible.Where(f => f.BigFall).OrderByDescending(Rank).Take(HighlightCount).ToList();
            Records = eligible.Where(f => f.RecordHigh || f.RecordLow).ToList();
        }

        /// <summary>
        /// Orders the highlights. Rates move in percentage points, not percent, so a point is weighted
        /// to sit alongside the percentage changes rather than always below them.
        /// </summary>
        private static double Rank(Fact fact) => fact.IsRate ? fact.Magnitude * 10 : fact.Magnitude;

        public bool IsPreset(int years) =>
            !Range.IsCustom && (years == 0 ? Range.Years == null : Range.Years == years);

        public static string PresetLabel(int years) =>
            years == 0 ? "All data" : years == 1 ? "1 year" : $"{years} years";
    }
}
