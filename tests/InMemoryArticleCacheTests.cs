using System.Collections.Generic;
using System.Threading.Tasks;
using myrssreader.Models;
using myrssreader.Services;
using Xunit;

namespace tests;

public class InMemoryArticleCacheTests
{
    [Fact]
    public async Task SetAndGetArticlesAsync_WorksCorrectly()
    {
        var cache = new InMemoryArticleCache();
        var articles = new List<Article> { new Article { Title = "A" } };
        await cache.SetArticlesAsync("key", articles);
        var result = await cache.GetArticlesAsync("key");
        Assert.Single(result);
        Assert.Equal("A", result[0].Title);
    }

    [Fact]
    public async Task ClearAsync_RemovesArticles()
    {
        var cache = new InMemoryArticleCache();
        await cache.SetArticlesAsync("key", new List<Article> { new Article { Title = "A" } });
        await cache.ClearAsync("key");
        var result = await cache.GetArticlesAsync("key");
        Assert.Empty(result);
    }
}
