using Markdig;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace DataGg.Web.Services;

/// <summary>One news article, written as a markdown file in the News folder.</summary>
public record NewsArticle(string Slug, string Title, DateTime Date, string Summary, string Html);

/// <summary>
/// The site's news. Each article is a markdown file in the News folder, named for its address
/// (News/a-big-update.md is /News/a-big-update), that opens with a few lines of detail:
/// <code>
/// ---
/// title: A big update
/// date: 2026-12-05
/// summary: One or two sentences for the news list and the home page.
/// ---
/// </code>
/// Adding or changing an article needs a deploy.
/// </summary>
public class NewsService
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder().UseAdvancedExtensions().Build();

    private readonly string _folder;
    private readonly bool _reload;
    private IReadOnlyList<NewsArticle> _articles;

    public NewsService(IWebHostEnvironment environment)
    {
        _folder = Path.Combine(environment.ContentRootPath, "News");

        // while developing, read the files on every visit so an edit shows straight away
        _reload = environment.IsDevelopment();
    }

    /// <summary>Every article, newest first.</summary>
    public IReadOnlyList<NewsArticle> Articles
    {
        get
        {
            if (_articles == null || _reload)
            {
                _articles = Load(_folder);
            }

            return _articles;
        }
    }

    public NewsArticle Find(string slug) =>
        Articles.FirstOrDefault(a => string.Equals(a.Slug, slug, StringComparison.OrdinalIgnoreCase));

    private static IReadOnlyList<NewsArticle> Load(string folder)
    {
        if (!Directory.Exists(folder))
        {
            return [];
        }

        return Directory.GetFiles(folder, "*.md")
            .Select(file => Parse(Path.GetFileNameWithoutExtension(file), File.ReadAllText(file)))
            .Where(article => article != null)
            .OrderByDescending(article => article.Date)
            .ThenBy(article => article.Slug)
            .ToList();
    }

    /// <summary>Reads one article. A file with no title or date is left out rather than shown half-finished.</summary>
    public static NewsArticle Parse(string slug, string text)
    {
        var lines = (text ?? string.Empty).Replace("\r\n", "\n").Split('\n');

        if (lines.Length == 0 || lines[0].Trim() != "---")
        {
            return null;
        }

        var end = Array.FindIndex(lines, 1, line => line.Trim() == "---");

        if (end < 0)
        {
            return null;
        }

        var details = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var line in lines[1..end])
        {
            var colon = line.IndexOf(':');

            if (colon > 0)
            {
                details[line[..colon].Trim()] = line[(colon + 1)..].Trim();
            }
        }

        if (!details.TryGetValue("title", out var title) || title.Length == 0
            || !details.TryGetValue("date", out var written)
            || !DateTime.TryParseExact(written, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return null;
        }

        details.TryGetValue("summary", out var summary);

        var body = string.Join("\n", lines[(end + 1)..]);

        return new NewsArticle(slug, title, date, summary ?? string.Empty, Markdown.ToHtml(body, Pipeline));
    }
}
