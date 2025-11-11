using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using myrssreader.Models;
using myrssreader.Services;

namespace myrssreader.Endpoints;

public static class ArticleEndpoints
{
    public static void MapArticleEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/articles", async (HttpContext context, ConfigService config, RssFetchService fetcher, ArticleAggregationService aggregator, IArticleCache cache) =>
        {
            var urls = config.GetFeedUrls();
            var allArticles = new List<Article>();
            var failedFeeds = 0;
            var fetchedFeeds = 0;
            var errors = new List<object>();
            foreach (var url in urls)
            {
                var articles = await fetcher.FetchFeedAsync(url);
                if (articles.Count == 0)
                {
                    failedFeeds++;
                    errors.Add(new { feedUrl = url, error = "Fetch failed or empty" });
                }
                else
                {
                    fetchedFeeds++;
                    allArticles.AddRange(articles);
                }
            }
            var options = new FilterOptions
            {
                Keyword = context.Request.Query["keyword"],
                Limit = int.TryParse(context.Request.Query["limit"], out var l) ? l : (int?)null,
                From = DateTime.TryParse(context.Request.Query["from"], out var from) ? from : (DateTime?)null,
                To = DateTime.TryParse(context.Request.Query["to"], out var to) ? to : (DateTime?)null,
                FeedUrl = null
            };
            var filtered = aggregator.FilterArticles(aggregator.AggregateArticles(allArticles), options);
            var result = new
            {
                articles = filtered,
                totalCount = filtered.Count,
                fetchedFeeds,
                failedFeeds,
                errors = errors.Count > 0 ? errors : null
            };
            await context.Response.WriteAsJsonAsync(result);
        })
        .RequireAuthorization();

        endpoints.MapGet("/api/articles/feed", async (HttpContext context, RssFetchService fetcher, ArticleAggregationService aggregator, IArticleCache cache) =>
        {
            var url = context.Request.Query["url"].ToString();
            if (string.IsNullOrWhiteSpace(url))
            {
                context.Response.StatusCode = 400;
                await context.Response.WriteAsJsonAsync(new { error = "Missing url parameter" });
                return;
            }
            var articles = await fetcher.FetchFeedAsync(url);
            var failedFeeds = articles.Count == 0 ? 1 : 0;
            var fetchedFeeds = articles.Count > 0 ? 1 : 0;
            var errors = failedFeeds == 1 ? new[] { new { feedUrl = url, error = "Fetch failed or empty" } } : null;
            var options = new FilterOptions
            {
                Keyword = context.Request.Query["keyword"],
                Limit = int.TryParse(context.Request.Query["limit"], out var l) ? l : (int?)null,
                From = DateTime.TryParse(context.Request.Query["from"], out var from) ? from : (DateTime?)null,
                To = DateTime.TryParse(context.Request.Query["to"], out var to) ? to : (DateTime?)null,
                FeedUrl = url
            };
            var filtered = aggregator.FilterArticles(aggregator.AggregateArticles(articles), options);
            var result = new
            {
                articles = filtered,
                totalCount = filtered.Count,
                fetchedFeeds,
                failedFeeds,
                errors
            };
            await context.Response.WriteAsJsonAsync(result);
        })
        .RequireAuthorization();
    }
}
