using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.ServiceModel.Syndication;
using System.Threading.Tasks;
using System.IO;
using System.Xml;
using System.Xml.Linq;
using Microsoft.Extensions.Logging;
using myrssreader.Models;

namespace myrssreader.Services;

public class RssFetchService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<RssFetchService> _logger;
    
    public RssFetchService(HttpClient httpClient, ILogger<RssFetchService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<List<Article>> FetchFeedAsync(string url)
    {
        var articles = new List<Article>();
        string? feedTitle = null;
        try
        {
            using var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();
            var contentString = await response.Content.ReadAsStringAsync();
            // Some feeds or tests may include escaped quotes; normalize to valid XML.
            var normalizedContent = contentString?.Replace("\\\"", "\"");
            
            // Try SyndicationFeed.Load first
            try
            {
                using var stringReader = new StringReader(normalizedContent);
                using var reader = XmlReader.Create(stringReader, new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore });
                var feed = SyndicationFeed.Load(reader);
                if (feed != null)
                {
                    feedTitle = feed.Title?.Text;
                    if (feed.Items.Any())
                    {
                        foreach (var item in feed.Items)
                        {
                            articles.Add(new Article
                            {
                                FeedUrl = url,
                                FeedTitle = feedTitle,
                                Title = item.Title?.Text,
                                Description = item.Summary?.Text,
                                Link = item.Links.Count > 0 ? item.Links[0].Uri.ToString() : null,
                                PublishedDate = item.PublishDate.UtcDateTime,
                                Author = item.Authors.Count > 0 ? item.Authors[0].Name : null
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // SyndicationFeed failed, will try fallback parser
                _logger.LogWarning(ex, "SyndicationFeed.Load failed for {Url}", url);
            }
            
            if (articles.Count > 0)
            {
                // Post-process to fill missing Author from raw XML <author> or dc:creator if Syndication omitted it
                try
                {
                    var xdocForAuthors = XDocument.Parse(normalizedContent);
                    XNamespace dc = "http://purl.org/dc/elements/1.1/";
                    
                    foreach (var art in articles)
                    {
                        if (string.IsNullOrEmpty(art.Author))
                        {
                            // Try to find matching item in XML
                            var allItems = xdocForAuthors.Descendants("item").ToList();
                            foreach (var raw in allItems)
                            {
                                var title = raw.Element("title")?.Value;
                                if (!string.IsNullOrEmpty(title) && title == art.Title)
                                {
                                    var authorVal = raw.Element("author")?.Value
                                        ?? raw.Element(dc + "creator")?.Value;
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
                return articles;
            }

            // If SyndicationFeed yielded no items or failed, try a lenient fallback parser for RSS 2.0 and RDF
            if (articles.Count == 0)
            {
                try
                {
                    var xdoc = XDocument.Parse(normalizedContent);
                    XNamespace dc = "http://purl.org/dc/elements/1.1/";
                    XNamespace rss10 = "http://purl.org/rss/1.0/";
                    
                    // Get feed title from channel or rdf:channel
                    var channelTitle = xdoc.Descendants().FirstOrDefault(e => e.Name.LocalName == "channel")
                        ?.Elements().FirstOrDefault(e => e.Name.LocalName == "title")?.Value;
                    if (!string.IsNullOrEmpty(channelTitle))
                    {
                        feedTitle = channelTitle;
                    }
                    
                    // Try to find items with or without namespace
                    var items = xdoc.Descendants().Where(e => e.Name.LocalName == "item").ToList();
                    
                    _logger.LogInformation("Found {Count} items in feed {Url}", items.Count, url);
                    
                    foreach (var item in items)
                    {
                        var title = item.Elements().FirstOrDefault(e => e.Name.LocalName == "title")?.Value;
                        var desc = item.Elements().FirstOrDefault(e => e.Name.LocalName == "description")?.Value;
                        var linkElem = item.Elements().FirstOrDefault(e => e.Name.LocalName == "link")?.Value;
                        var pub = item.Elements().FirstOrDefault(e => e.Name.LocalName == "pubDate")?.Value 
                                  ?? item.Elements().FirstOrDefault(e => e.Name.LocalName == "date")?.Value;
                        var author = item.Elements().FirstOrDefault(e => e.Name.LocalName == "author")?.Value 
                                     ?? item.Elements().FirstOrDefault(e => e.Name.LocalName == "creator")?.Value;
                        
                        DateTime published = DateTime.MinValue;
                        if (!string.IsNullOrEmpty(pub) && DateTime.TryParse(pub, out var dt))
                            published = dt.ToUniversalTime();
                        
                        articles.Add(new Article
                        {
                            FeedUrl = url,
                            FeedTitle = feedTitle,
                            Title = title,
                            Description = desc,
                            Link = linkElem,
                            PublishedDate = published,
                            Author = author
                        });
                    }
                    
                    _logger.LogInformation("Successfully parsed {Count} articles from {Url}", articles.Count, url);
                }
                catch (Exception ex)
                {
                    // ignore fallback parse errors
                    _logger.LogWarning(ex, "Fallback parser failed for {Url}", url);
                }
            }
        }
        catch (Exception ex)
        {
            // エラー時は空リスト返却（エラーハンドリングはAPI側で）
            _logger.LogError(ex, "Failed to fetch feed from {Url}", url);
        }
        return articles;
    }
}
