using System;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using myrssreader.Services;
using Xunit;

namespace tests;

public class WindowsInsiderFeedTests
{
    [Fact]
    public async Task FetchWindowsInsiderFeed_WithUserAgent_ShouldSucceed()
    {
        // Configure HttpClient with User-Agent (same as Program.cs)
        var client = new HttpClient();
        client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
        client.Timeout = TimeSpan.FromSeconds(30);
        
        var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
        var logger = loggerFactory.CreateLogger<RssFetchService>();
        
        var service = new RssFetchService(client, logger);
        var articles = await service.FetchFeedAsync("https://blogs.windows.com/windows-insider/tag/windows-insider-program/feed/");
        
        // Verify we got articles
        Assert.NotNull(articles);
        Assert.NotEmpty(articles);
        
        // Verify articles have required fields
        foreach (var article in articles)
        {
            Assert.NotNull(article.Title);
            Assert.NotNull(article.Link);
            Assert.True(article.PublishedDate > DateTime.MinValue);
        }
    }
    
    [Fact]
    public async Task FetchWindowsInsiderFeed_WithoutUserAgent_MayFail()
    {
        // Test without User-Agent to demonstrate the issue
        var client = new HttpClient();
        
        var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
        var logger = loggerFactory.CreateLogger<RssFetchService>();
        
        var service = new RssFetchService(client, logger);
        var articles = await service.FetchFeedAsync("https://blogs.windows.com/windows-insider/tag/windows-insider-program/feed/");
        
        // Without User-Agent, some feeds may return empty or fail
        // This test documents the issue
        Assert.NotNull(articles);
    }
}
