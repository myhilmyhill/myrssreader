using System;
using System.Collections.Generic;
using System.Net.Http;
using System.ServiceModel.Syndication;
using System.Threading.Tasks;
using System.IO;
using System.Xml;
using System.Xml.Linq;
using myrssreader.Models;

namespace myrssreader.Services;

public class RssFetchService
{
    private readonly HttpClient _httpClient;
    public RssFetchService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<Article>> FetchFeedAsync(string url)
    {
        var articles = new List<Article>();
        try
        {
            using var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();
            var contentString = await response.Content.ReadAsStringAsync();
            // Some feeds or tests may include escaped quotes; normalize to valid XML.
            var normalizedContent = contentString?.Replace("\\\"", "\"");
            using var stringReader = new StringReader(normalizedContent);
            using var reader = XmlReader.Create(stringReader);
            var feed = SyndicationFeed.Load(reader);
            if (feed != null)
            {
                foreach (var item in feed.Items)
                {
                    articles.Add(new Article
                    {
                        FeedUrl = url,
                        Title = item.Title?.Text,
                        Description = item.Summary?.Text,
                        Link = item.Links.Count > 0 ? item.Links[0].Uri.ToString() : null,
                        PublishedDate = item.PublishDate.UtcDateTime,
                        Author = item.Authors.Count > 0 ? item.Authors[0].Name : null
                    });
                }

                // Post-process to fill missing Author from raw XML <author> if Syndication omitted it
                try
                {
                    var xdocForAuthors = XDocument.Parse(normalizedContent);
                    var rawItems = xdocForAuthors.Descendants("item");
                    foreach (var art in articles)
                    {
                        if (string.IsNullOrEmpty(art.Author))
                        {
                            foreach (var raw in rawItems)
                            {
                                var title = raw.Element("title")?.Value;
                                if (!string.IsNullOrEmpty(title) && title == art.Title)
                                {
                                    var authorVal = raw.Element("author")?.Value
                                        ?? raw.Element("dc:creator")?.Value;
                                    if (!string.IsNullOrEmpty(authorVal))
                                    {
                                        art.Author = authorVal;
                                    }
                                    break;
                                }
                            }
                        }
                    }
                }
                catch
                {
                    // ignore author enrichment errors
                }
            }

            // If SyndicationFeed yielded no items or failed, try a lenient fallback parser
            if (articles.Count == 0)
            {
                try
                {
                    var xdoc = XDocument.Parse(normalizedContent);
                    foreach (var item in xdoc.Descendants("item"))
                    {
                        var title = item.Element("title")?.Value;
                        var desc = item.Element("description")?.Value;
                        var linkElem = item.Element("link")?.Value;
                        var pub = item.Element("pubDate")?.Value;
                        var author = item.Element("author")?.Value;
                        DateTime published = DateTime.MinValue;
                        if (!string.IsNullOrEmpty(pub) && DateTime.TryParse(pub, out var dt))
                            published = dt.ToUniversalTime();
                        articles.Add(new Article
                        {
                            FeedUrl = url,
                            Title = title,
                            Description = desc,
                            Link = linkElem,
                            PublishedDate = published,
                            Author = author
                        });
                    }
                }
                catch
                {
                    // ignore fallback parse errors
                }
            }
        }
        catch
        {
            // エラー時は空リスト返却（エラーハンドリングはAPI側で）
        }
        return articles;
    }
}
