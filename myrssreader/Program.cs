using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using myrssreader.Endpoints;
using myrssreader.Models;
using myrssreader.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<ConfigService>();
builder.Services.AddSingleton<ArticleAggregationService>();
builder.Services.AddSingleton<IArticleCache, InMemoryArticleCache>();
builder.Services.AddHttpClient<RssFetchService>();
builder.Services.AddRazorPages();

var app = builder.Build();
app.MapArticleEndpoints();
app.MapRazorPages();
app.Run();
