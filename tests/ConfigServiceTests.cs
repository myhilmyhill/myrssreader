using System;
using System.Collections;
using System.Collections.Generic;
using myrssreader.Services;
using Xunit;

namespace tests;

public class ConfigServiceTests
{
    [Fact]
    public void GetFeedUrls_ReturnsAllUrlsFromEnvVars()
    {
        Environment.SetEnvironmentVariable("FEED_URLS_1", "https://foo.example.com/rss,https://bar.example.com/rss");
        Environment.SetEnvironmentVariable("FEED_URLS_2", "https://baz.example.com/rss");
        var service = new ConfigService();
        var urls = service.GetFeedUrls();
        Assert.Contains("https://foo.example.com/rss", urls);
        Assert.Contains("https://bar.example.com/rss", urls);
        Assert.Contains("https://baz.example.com/rss", urls);
    }
}
