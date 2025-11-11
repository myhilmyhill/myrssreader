using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using myrssreader.Models;

namespace myrssreader.Services;

public class ArticleAggregationService
{
    public IReadOnlyList<Article> AggregateArticles(IEnumerable<Article> articles)
    {
        // 単純集約（重複排除はFeed+Linkで）
        return articles
            .GroupBy(a => (a.FeedUrl, a.Link))
            .Select(g => g.First())
            .OrderByDescending(a => a.PublishedDate)
            .ToList();
    }

    public IReadOnlyList<Article> FilterArticles(IEnumerable<Article> articles, FilterOptions options)
    {
        var list = articles.ToList();
        if (!string.IsNullOrWhiteSpace(options.Keyword))
        {
            var kw = options.Keyword;
            list = list.FindAll(a => (!string.IsNullOrEmpty(a.Title) && a.Title.Contains(kw, StringComparison.OrdinalIgnoreCase))
                || (!string.IsNullOrEmpty(a.Description) && a.Description.Contains(kw, StringComparison.OrdinalIgnoreCase)));
        }
        var fromDate = options.From ?? DateTime.UtcNow.AddMonths(-1);
        list = list.FindAll(a => a.PublishedDate >= fromDate);
        
        if (options.To.HasValue)
            list = list.FindAll(a => a.PublishedDate <= options.To.Value);
        if (!string.IsNullOrWhiteSpace(options.FeedUrl))
            list = list.FindAll(a => a.FeedUrl == options.FeedUrl);
        if (options.Limit.HasValue)
            list = list.Take(options.Limit.Value).ToList();
        return list;
    }
}
