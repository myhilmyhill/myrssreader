using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using myrssreader.Endpoints;
using myrssreader.Models;
using myrssreader.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<ConfigService>();
builder.Services.AddSingleton<ArticleAggregationService>();
builder.Services.AddSingleton<ArticleService>();
builder.Services.AddSingleton<IArticleCache, InMemoryArticleCache>();
builder.Services.AddHttpClient<RssFetchService>()
    .ConfigureHttpClient(client =>
    {
        client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
        client.Timeout = TimeSpan.FromSeconds(30);
    });

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var jwtSecret = builder.Configuration["Authentication:Jwt:SecretKey"] ?? throw new InvalidOperationException("JWT SecretKey is not configured.");
        var key = System.Text.Encoding.UTF8.GetBytes(jwtSecret);

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(key),
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
        
        // クッキーからトークンを取得
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                // Authorizationヘッダーがない場合、クッキーから取得
                if (string.IsNullOrEmpty(context.Token))
                {
                    context.Token = context.Request.Cookies["AuthToken"];
                }
                return Task.CompletedTask;
            },
            OnChallenge = context =>
            {
                // 認証が必要な場合、ルートパスにリダイレクト
                context.HandleResponse();
                if (!context.Response.HasStarted)
                {
                    context.Response.Redirect("/");
                }
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddRazorPages()
    .AddRazorPagesOptions(options =>
    {
        options.Conventions.AuthorizePage("/Articles");
    });

var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapAuthEndpoints();
app.MapArticleEndpoints();
app.MapRazorPages();
app.Run();
