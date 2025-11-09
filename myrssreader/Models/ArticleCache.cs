using System.Collections.Generic;
using System.Threading.Tasks;

namespace myrssreader.Models;

public interface IArticleCache
{
    Task<IReadOnlyList<Article>> GetArticlesAsync(string cacheKey);
    Task SetArticlesAsync(string cacheKey, IReadOnlyList<Article> articles);
    Task ClearAsync(string cacheKey);
}
