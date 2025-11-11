using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using myrssreader.Models;

namespace myrssreader.Services;

public class InMemoryArticleCache : IArticleCache
{
    private readonly ConcurrentDictionary<string, (IReadOnlyList<Article> articles, DateTime cachedAt)> _cache = new();

    public Task<(IReadOnlyList<Article> articles, DateTime? cachedAt)> GetArticlesAsync(string cacheKey)
    {
        if (_cache.TryGetValue(cacheKey, out var cached))
        {
            return Task.FromResult<(IReadOnlyList<Article>, DateTime?)>((cached.articles, cached.cachedAt));
        }
        return Task.FromResult<(IReadOnlyList<Article>, DateTime?)>((new List<Article>(), null));
    }

    public Task SetArticlesAsync(string cacheKey, IReadOnlyList<Article> articles, DateTime cachedAt)
    {
        _cache[cacheKey] = (articles, cachedAt);
        return Task.CompletedTask;
    }

    public Task ClearAsync(string cacheKey)
    {
        _cache.TryRemove(cacheKey, out _);
        return Task.CompletedTask;
    }
}
