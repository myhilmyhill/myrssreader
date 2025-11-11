using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using myrssreader.Models;
using myrssreader.Services;

namespace myrssreader.Pages;

[Authorize]
public class ArticlesModel : PageModel
{
    private readonly ConfigService _config;
    private readonly RssFetchService _fetcher;
    private readonly ArticleAggregationService _aggregator;

    public List<Article> Articles { get; set; } = new();
    public int FetchedFeeds { get; set; }
    public int FailedFeeds { get; set; }
    public List<string> Errors { get; set; } = new();
    public FilterOptions Options { get; set; } = new();

    public ArticlesModel(ConfigService config, RssFetchService fetcher, ArticleAggregationService aggregator)
    {
        _config = config;
        _fetcher = fetcher;
        _aggregator = aggregator;
    }

    public async Task OnGetAsync(string? keyword, int? limit, DateTime? from, DateTime? to)
    {
        var urls = _config.GetFeedUrls();
        var allArticles = new List<Article>();

        foreach (var url in urls)
        {
            var articles = await _fetcher.FetchFeedAsync(url);
            if (articles.Count == 0)
            {
                FailedFeeds++;
                Errors.Add($"{url} - Fetch failed or empty");
            }
            else
            {
                FetchedFeeds++;
                allArticles.AddRange(articles);
            }
        }

        Options = new FilterOptions
        {
            Keyword = keyword,
            Limit = limit,
            From = from,
            To = to,
            FeedUrl = null
        };

        var filtered = _aggregator.FilterArticles(_aggregator.AggregateArticles(allArticles), Options);
        Articles = filtered.ToList();
    }
}
