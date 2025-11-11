using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace myrssreader.Models;

public interface IArticleCache
{
    Task<(IReadOnlyList<Article> articles, DateTime? cachedAt)> GetArticlesAsync(string cacheKey);
    Task SetArticlesAsync(string cacheKey, IReadOnlyList<Article> articles, DateTime cachedAt);
    Task ClearAsync(string cacheKey);
}
