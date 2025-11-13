using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;
using myrssreader.Models;
using myrssreader.Services;

namespace myrssreader.Endpoints;

public static class ArticleEndpoints
{
    public static void MapArticleEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/articles", async (HttpContext context, ArticleService articleService) =>
        {
            var options = new FilterOptions
            {
                Keyword = context.Request.Query["keyword"],
                Limit = int.TryParse(context.Request.Query["limit"], out var l) ? l : (int?)null,
                From = DateTime.TryParse(context.Request.Query["from"], out var from) ? from : (DateTime?)null,
                To = DateTime.TryParse(context.Request.Query["to"], out var to) ? to : (DateTime?)null,
                FeedUrl = null,
                Page = int.TryParse(context.Request.Query["page"], out var page) && page > 0 ? page : 1,
                PageSize = int.TryParse(context.Request.Query["pageSize"], out var pageSize) && pageSize > 0 ? pageSize : 20
            };

            var result = await articleService.GetArticlesAsync(options);

            var response = new
            {
                articles = result.Articles,
                totalCount = result.TotalCount,
                page = options.Page,
                pageSize = options.PageSize,
                totalPages = (int)Math.Ceiling((double)result.TotalCount / options.PageSize),
                cached = result.Cached,
                cachedAt = result.CachedAt
            };
            await context.Response.WriteAsJsonAsync(response);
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
            
            var cacheKey = $"feed_{url}";
            const int cacheExpirationMinutes = 10;
            
            // キャッシュから取得
            var (cachedArticles, cachedAt) = await cache.GetArticlesAsync(cacheKey);
            var now = DateTime.UtcNow;
            
            IReadOnlyList<Article> allArticles;
            
            // キャッシュが有効かチェック
            if (cachedAt.HasValue && (now - cachedAt.Value).TotalMinutes < cacheExpirationMinutes && cachedArticles.Count > 0)
            {
                allArticles = cachedArticles;
            }
            else
            {
                // キャッシュが無効または古い場合は新規フェッチ
                var fetchedArticles = await fetcher.FetchFeedAsync(url);
                allArticles = aggregator.AggregateArticles(fetchedArticles);
                await cache.SetArticlesAsync(cacheKey, allArticles, now);
            }
            
            // フィルタリングオプションの取得
            var options = new FilterOptions
            {
                Keyword = context.Request.Query["keyword"],
                Limit = int.TryParse(context.Request.Query["limit"], out var l) ? l : (int?)null,
                From = DateTime.TryParse(context.Request.Query["from"], out var from) ? from : (DateTime?)null,
                To = DateTime.TryParse(context.Request.Query["to"], out var to) ? to : (DateTime?)null,
                FeedUrl = url,
                Page = int.TryParse(context.Request.Query["page"], out var page) && page > 0 ? page : 1,
                PageSize = int.TryParse(context.Request.Query["pageSize"], out var pageSize) && pageSize > 0 ? pageSize : 20
            };
            
            // キャッシュされた全件からフィルタリング
            var filtered = aggregator.FilterArticles(allArticles, options);
            
            // Total countはページング前の総数を取得
            var totalCount = options.Limit.HasValue 
                ? filtered.Count 
                : aggregator.GetFilteredCount(allArticles, options);
            
            var result = new
            {
                articles = filtered,
                totalCount = totalCount,
                page = options.Page,
                pageSize = options.PageSize,
                totalPages = (int)Math.Ceiling((double)totalCount / options.PageSize),
                cached = cachedAt.HasValue && (now - cachedAt.Value).TotalMinutes < cacheExpirationMinutes,
                cachedAt = cachedAt
            };
            await context.Response.WriteAsJsonAsync(result);
        })
        .RequireAuthorization();
    }
}
