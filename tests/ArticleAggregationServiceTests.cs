using System;
using System.Collections.Generic;
using myrssreader.Models;
using myrssreader.Services;
using Xunit;

namespace tests;

public class ArticleAggregationServiceTests
{
    [Fact]
    public void AggregateArticles_RemovesDuplicatesAndSortsByDate()
    {
        var articles = new List<Article>
        {
            new Article { FeedUrl = "A", Link = "L1", Title = "T1", PublishedDate = new DateTime(2025,11,1) },
            new Article { FeedUrl = "A", Link = "L1", Title = "T1", PublishedDate = new DateTime(2025,11,1) },
            new Article { FeedUrl = "B", Link = "L2", Title = "T2", PublishedDate = new DateTime(2025,11,2) }
        };
        var service = new ArticleAggregationService();
        var result = service.AggregateArticles(articles);
        Assert.Equal(2, result.Count);
        Assert.Equal("L2", result[0].Link); // newest first
        Assert.Equal("L1", result[1].Link);
    }

    [Fact]
    public void FilterArticles_FiltersByKeywordAndDate()
    {
        var articles = new List<Article>
        {
            new Article { Title = "Docker", Description = "Container", PublishedDate = new DateTime(2025,11,1) },
            new Article { Title = "Kubernetes", Description = "Orchestration", PublishedDate = new DateTime(2025,11,2) }
        };
        var service = new ArticleAggregationService();
        var options = new FilterOptions { Keyword = "Docker", From = new DateTime(2025,11,1), To = new DateTime(2025,11,1) };
        var result = service.FilterArticles(articles, options);
        Assert.Single(result);
        Assert.Equal("Docker", result[0].Title);
    }
}
