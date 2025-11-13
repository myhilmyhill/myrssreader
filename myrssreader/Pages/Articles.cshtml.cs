using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using myrssreader.Models;
using myrssreader.Services;

namespace myrssreader.Pages;

[Authorize]
public class ArticlesModel : PageModel
{
    private readonly ArticleService _articleService;

    public List<Article> Articles { get; set; } = new();
    public int TotalCount { get; set; }
    public bool Cached { get; set; }
    public DateTime? CachedAt { get; set; }
    public List<string> Errors { get; set; } = new();
    public FilterOptions Options { get; set; } = new();
    public int TotalPages { get; set; }
    public int CurrentPage { get; set; }

    public ArticlesModel(ArticleService articleService)
    {
        _articleService = articleService;
    }

    public async Task OnGetAsync(string? keyword, int? limit, DateTime? from, DateTime? to, string? feedUrl, int? page, int? pageSize)
    {
        Options = new FilterOptions
        {
            Keyword = keyword,
            Limit = limit,
            From = from,
            To = to,
            FeedUrl = feedUrl,
            Page = page ?? 1,
            PageSize = pageSize ?? 50
        };

        var result = await _articleService.GetArticlesAsync(Options);
        
        Articles = result.Articles.ToList();
        TotalCount = result.TotalCount;
        Cached = result.Cached;
        CachedAt = result.CachedAt;
        CurrentPage = Options.Page;
        TotalPages = (int)Math.Ceiling((double)TotalCount / Options.PageSize);
    }
}
