using DataGg.Web.Models;
using DataGg.Web.Services;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;

namespace DataGg.Web.Pages
{
    /// <summary>The news list at /News, and one article at /News/its-file-name.</summary>
    public class NewsModel : BreadcrumPageModel
    {
        private readonly NewsService _news;

        public NewsModel(NewsService news)
        {
            _news = news;
        }

        public IReadOnlyList<NewsArticle> Articles { get; private set; } = [];

        /// <summary>The article being read, or null on the list.</summary>
        public NewsArticle Article { get; private set; }

        public IActionResult OnGet(string slug)
        {
            if (string.IsNullOrEmpty(slug))
            {
                Articles = _news.Articles;
                Breadcrums.Add(new Breadcrum("News", string.Empty));
                return Page();
            }

            Article = _news.Find(slug);

            if (Article == null)
            {
                return NotFound();
            }

            Breadcrums.Add(new Breadcrum("News", "/News"));
            Breadcrums.Add(new Breadcrum(Article.Title, string.Empty));
            return Page();
        }
    }
}
