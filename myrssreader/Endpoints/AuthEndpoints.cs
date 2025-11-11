using Google.Apis.Auth;
using Microsoft.AspNetCore.Authorization;

namespace myrssreader.Endpoints;

public static class AuthEndpoints
{
    public record LoginRequest(string IdToken);
    public record LoginResponse(bool Success, string? Email, string? Name, string? Error);
    public record ConfigResponse(string GoogleClientId, string FirebaseApiKey, string FirebaseAuthDomain);

    public static void MapAuthEndpoints(this WebApplication app)
    {
        var auth = app.MapGroup("/api/auth");

        // Google Client IDとFirebase設定を取得（フロントエンド用）
        auth.MapGet("/config", (IConfiguration config) =>
        {
            var clientId = config["Authentication:Google:ClientId"] ?? "";
            var firebaseApiKey = config["Firebase:ApiKey"] ?? "";
            var firebaseAuthDomain = config["Firebase:AuthDomain"] ?? "";
            return Results.Ok(new ConfigResponse(
                GoogleClientId: clientId,
                FirebaseApiKey: firebaseApiKey,
                FirebaseAuthDomain: firebaseAuthDomain
            ));
        })
        .AllowAnonymous();

        // Google ID Tokenを検証してクッキーを設定
        auth.MapPost("/google/verify", async (LoginRequest request, IConfiguration config, HttpContext context) =>
        {
            try
            {
                var settings = new GoogleJsonWebSignature.ValidationSettings
                {
                    Audience = new[] { config["Authentication:Google:ClientId"] }
                };

                var payload = await GoogleJsonWebSignature.ValidateAsync(request.IdToken, settings);
                
                // JWTトークンをHTTP-Onlyクッキーに保存
                context.Response.Cookies.Append("AuthToken", request.IdToken, new CookieOptions
                {
                    HttpOnly = true,
                    Secure = false, // 開発環境ではfalse、本番環境ではtrueに
                    SameSite = SameSiteMode.Lax,
                    Expires = DateTimeOffset.UtcNow.AddHours(1)
                });
                
                return Results.Ok(new LoginResponse(
                    Success: true,
                    Email: payload.Email,
                    Name: payload.Name,
                    Error: null
                ));
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new LoginResponse(
                    Success: false,
                    Email: null,
                    Name: null,
                    Error: ex.Message
                ));
            }
        })
        .AllowAnonymous();

        // 認証が必要なテストエンドポイント
        auth.MapGet("/me", (HttpContext context) =>
        {
            var user = context.User;
            return Results.Ok(new
            {
                IsAuthenticated = user.Identity?.IsAuthenticated ?? false,
                Name = user.Identity?.Name,
                Claims = user.Claims.Select(c => new { c.Type, c.Value })
            });
        })
        .RequireAuthorization();
    }
}
