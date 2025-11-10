using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using myrssreader.Endpoints;
using myrssreader.Models;
using myrssreader.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<ConfigService>();
builder.Services.AddSingleton<ArticleAggregationService>();
builder.Services.AddSingleton<IArticleCache, InMemoryArticleCache>();
builder.Services.AddHttpClient<RssFetchService>()
    .ConfigureHttpClient(client =>
    {
        client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
        client.Timeout = TimeSpan.FromSeconds(30);
    });
builder.Services.AddRazorPages();

var app = builder.Build();
app.UseStaticFiles();
app.MapArticleEndpoints();
app.MapRazorPages();
app.Run();
