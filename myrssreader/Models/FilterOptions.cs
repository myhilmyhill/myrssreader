using System;

namespace myrssreader.Models;

public class FilterOptions
{
    public string? Keyword { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public int? Limit { get; set; }
    public string? FeedUrl { get; set; }
}
