using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using myrssreader.Models;

namespace myrssreader.Services;

public class InMemoryArticleCache : IArticleCache
{
    private readonly ConcurrentDictionary<string, IReadOnlyList<Article>> _cache = new();

    public Task<IReadOnlyList<Article>> GetArticlesAsync(string cacheKey)
    {
        _cache.TryGetValue(cacheKey, out var articles);
        return Task.FromResult(articles ?? new List<Article>());
    }

    public Task SetArticlesAsync(string cacheKey, IReadOnlyList<Article> articles)
    {
        _cache[cacheKey] = articles;
        return Task.CompletedTask;
    }

    public Task ClearAsync(string cacheKey)
    {
        _cache.TryRemove(cacheKey, out _);
        return Task.CompletedTask;
    }
}
