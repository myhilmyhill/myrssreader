using System;

namespace myrssreader.Models;

public class Article
{
    public string? FeedUrl { get; set; }
    public string? FeedTitle { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? Link { get; set; }
    public DateTime PublishedDate { get; set; }
    public string? Author { get; set; }
}
