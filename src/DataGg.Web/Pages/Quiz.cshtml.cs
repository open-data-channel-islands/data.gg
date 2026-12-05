using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using DataGg.Web.Charts;
using DataGg.Web.Models;
using DataGg.Web.Services;

namespace DataGg.Web.Pages
{
    public class QuizModel : BreadcrumPageModel
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        private readonly CacheManager _cacheManager;

        public QuizModel(CacheManager cacheManager)
        {
            _cacheManager = cacheManager;
            Breadcrums.Add(new Breadcrum("Quiz", string.Empty));
        }

        public bool HasData { get; private set; }

        /// <summary>Every question that can be asked, for the page's script to draw a round from.</summary>
        public string Json { get; private set; }

        public int KidsCount { get; private set; }
        public int AdultsCount { get; private set; }

        public async Task OnGetAsync()
        {
            if (!_cacheManager.DataCache.IsCached)
            {
                return;
            }

            // a new draw on every visit, so the years and choices differ each time
            var questions = Quiz.Build(await _cacheManager.DataCache.Get(), new Random());

            KidsCount = questions.Count(q => q.Level == Quiz.Kids);
            AdultsCount = questions.Count(q => q.Level == Quiz.Adults);
            HasData = KidsCount > 0 && AdultsCount > 0;
            Json = JsonSerializer.Serialize(questions, JsonOptions);
        }
    }
}
