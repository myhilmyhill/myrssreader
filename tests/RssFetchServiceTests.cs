using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using myrssreader.Services;
using Xunit;
using myrssreader.Models;

namespace tests;

public class RssFetchServiceTests
{
    [Fact]
    public async Task FetchFeedAsync_ReturnsArticlesFromValidRss()
    {
        var xml = """
        <rss version=\"2.0\"><channel><item><title>Test</title><link>http://x.com</link><description>Desc</description><pubDate>Mon, 03 Nov 2025 10:00:00 GMT</pubDate><author>Author</author></item></channel></rss>
        """;
        var handler = new MockHttpMessageHandler(xml);
        var client = new HttpClient(handler);
        var service = new RssFetchService(client, Microsoft.Extensions.Logging.Abstractions.NullLogger<RssFetchService>.Instance);
        var articles = await service.FetchFeedAsync("http://dummy");
        Assert.Single(articles);
        Assert.Equal("Test", articles[0].Title);
        Assert.Equal("Desc", articles[0].Description);
        Assert.Equal("Author", articles[0].Author);
    }

    private class MockHttpMessageHandler : HttpMessageHandler
    {
        private readonly string _content;
        public MockHttpMessageHandler(string content) => _content = content;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(_content)
            };
            return Task.FromResult(response);
        }
    }
}
