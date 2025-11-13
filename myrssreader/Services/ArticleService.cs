using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using myrssreader.Models;

namespace myrssreader.Services;

public class ArticleService
{
    private readonly ConfigService _config;
    private readonly RssFetchService _fetcher;
    private readonly ArticleAggregationService _aggregator;
    private readonly IArticleCache _cache;
    private readonly ILogger<ArticleService> _logger;

    public ArticleService(
        ConfigService config,
        RssFetchService fetcher,
        ArticleAggregationService aggregator,
        IArticleCache cache,
        ILogger<ArticleService> logger)
    {
        _config = config;
        _fetcher = fetcher;
        _aggregator = aggregator;
        _cache = cache;
        _logger = logger;
    }

    public async Task<ArticleResult> GetArticlesAsync(FilterOptions options)
    {
        const string cacheKey = "all_articles";
        const int cacheExpirationMinutes = 10;

        // キャッシュから取得
        var (cachedArticles, cachedAt) = await _cache.GetArticlesAsync(cacheKey);
        var now = DateTime.UtcNow;

        _logger.LogInformation($"Cache check: cachedAt={cachedAt}, count={cachedArticles.Count}, expired={(cachedAt.HasValue ? (now - cachedAt.Value).TotalMinutes : -1)} minutes");

        IReadOnlyList<Article> allArticles;
        bool isFromCache;

        // キャッシュが有効かチェック
        if (cachedAt.HasValue && (now - cachedAt.Value).TotalMinutes < cacheExpirationMinutes && cachedArticles.Count > 0)
        {
            _logger.LogInformation("Using cached articles");
            allArticles = cachedArticles;
            isFromCache = true;
        }
        else
        {
            _logger.LogInformation("Cache expired or empty, fetching from feeds");
            var urls = _config.GetFeedUrls();
            var fetchedArticles = new List<Article>();

            foreach (var url in urls)
            {
                var articles = await _fetcher.FetchFeedAsync(url);
                if (articles.Count > 0)
                {
                    fetchedArticles.AddRange(articles);
                }
            }

            // 集約してキャッシュに保存
            allArticles = _aggregator.AggregateArticles(fetchedArticles);
            await _cache.SetArticlesAsync(cacheKey, allArticles, now);
            _logger.LogInformation($"Cached {allArticles.Count} articles at {now}");
            isFromCache = false;
            cachedAt = now;
        }

        // フィルタリング
        var filtered = _aggregator.FilterArticles(allArticles, options);
        
        // Total countはページング前の総数を取得
        var totalCount = options.Limit.HasValue 
            ? filtered.Count 
            : _aggregator.GetFilteredCount(allArticles, options);

        return new ArticleResult
        {
            Articles = filtered,
            TotalCount = totalCount,
            Cached = isFromCache,
            CachedAt = cachedAt
        };
    }
}

public class ArticleResult
{
    public IReadOnlyList<Article> Articles { get; set; } = new List<Article>();
    public int TotalCount { get; set; }
    public bool Cached { get; set; }
    public DateTime? CachedAt { get; set; }
}
