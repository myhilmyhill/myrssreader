using Google.Apis.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;

namespace myrssreader.Endpoints;

public static class AuthEndpoints
{
    public record LoginRequest(string IdToken);
    public record LoginResponse(bool Success, string? Email, string? Name, string? Error);
    public record ConfigResponse(string GoogleClientId, string FirebaseApiKey, string FirebaseAuthDomain);
    
    // GitHub API Models
    public record GitHubTokenResponse([property: JsonPropertyName("access_token")] string? AccessToken);
    public record GitHubErrorResponse([property: JsonPropertyName("error")] string? Error, 
                                      [property: JsonPropertyName("error_description")] string? ErrorDescription);
    public record GitHubUser(string Login, string? Name, string? Email);
    public record GitHubEmail(string Email, bool Primary, bool Verified);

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
                
                var token = GenerateJwtToken(payload.Email, payload.Name, config);
                SetAuthCookie(context, token);
                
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

        // GitHub Login (PKCE Flow with S256)
        auth.MapGet("/github/login", (IConfiguration config, HttpContext context) =>
        {
            var clientId = config["Authentication:GitHub:ClientId"];
            var verifier = GenerateCodeVerifier();
            var challenge = GenerateCodeChallenge(verifier);
            
            // Store verifier in HttpOnly cookie
            context.Response.Cookies.Append("GitHubVerifier", verifier, new CookieOptions
            {
                HttpOnly = true,
                Secure = false, // 開発環境ではfalse
                SameSite = SameSiteMode.Lax,
                Expires = DateTimeOffset.UtcNow.AddMinutes(10)
            });

            var redirectUri = "https://github.com/login/oauth/authorize" +
                $"?client_id={clientId}" +
                "&scope=user:email" +
                $"&code_challenge={challenge}" +
                "&code_challenge_method=S256";
                
            return Results.Redirect(redirectUri);
        })
        .AllowAnonymous();

        // GitHub Callback (PKCE Flow)
        auth.MapGet("/github/callback", async (string code, IConfiguration config, IHttpClientFactory httpClientFactory, HttpContext context, ILogger<Program> logger) =>
        {
            try
            {
                var verifier = context.Request.Cookies["GitHubVerifier"];
                context.Response.Cookies.Delete("GitHubVerifier");
                
                if (string.IsNullOrEmpty(verifier)) 
                {
                    logger.LogWarning("Missing code verifier in callback");
                    return Results.BadRequest("Missing code verifier. Please try logging in again.");
                }

                var client = httpClientFactory.CreateClient();
                client.DefaultRequestHeaders.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));
                
                var clientId = config["Authentication:GitHub:ClientId"];
                var clientSecret = config["Authentication:GitHub:ClientSecret"];
                
                if (string.IsNullOrEmpty(clientSecret))
                {
                    logger.LogError("GitHub ClientSecret is not configured");
                    return Results.BadRequest("GitHub authentication is not properly configured. Please contact the administrator.");
                }
                
                logger.LogInformation("Exchanging code for token with PKCE");

                var tokenResponse = await client.PostAsJsonAsync("https://github.com/login/oauth/access_token", new
                {
                    client_id = clientId,
                    client_secret = clientSecret,
                    code = code,
                    code_verifier = verifier
                });
                
                var responseBody = await tokenResponse.Content.ReadAsStringAsync();
                logger.LogInformation("GitHub token response status: {StatusCode}, Body: {Body}", 
                    tokenResponse.StatusCode, responseBody);
                
                if (!tokenResponse.IsSuccessStatusCode) 
                {
                    logger.LogError("Failed to exchange code. Status: {StatusCode}, Response: {Response}", 
                        tokenResponse.StatusCode, responseBody);
                    return Results.BadRequest($"Failed to exchange code: {responseBody}");
                }
                
                var tokenData = await tokenResponse.Content.ReadFromJsonAsync<GitHubTokenResponse>();
                if (string.IsNullOrEmpty(tokenData?.AccessToken)) 
                {
                    logger.LogError("Invalid token response. Response body: {Body}", responseBody);
                    return Results.BadRequest($"Invalid token response: {responseBody}");
                }

                logger.LogInformation("Successfully obtained access token");

                // Get User Profile
                client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", tokenData.AccessToken);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("myrssreader");
                
                var userResponse = await client.GetAsync("https://api.github.com/user");
                if (!userResponse.IsSuccessStatusCode) 
                {
                    logger.LogError("Failed to get user profile. Status: {StatusCode}", userResponse.StatusCode);
                    return Results.BadRequest("Failed to get user profile");
                }
                
                var userData = await userResponse.Content.ReadFromJsonAsync<GitHubUser>();
                
                // Get User Email (if private)
                string? email = userData?.Email;
                if (string.IsNullOrEmpty(email))
                {
                    var emailsResponse = await client.GetAsync("https://api.github.com/user/emails");
                    if (emailsResponse.IsSuccessStatusCode)
                    {
                        var emails = await emailsResponse.Content.ReadFromJsonAsync<GitHubEmail[]>();
                        email = emails?.FirstOrDefault(e => e.Primary && e.Verified)?.Email 
                                ?? emails?.FirstOrDefault(e => e.Verified)?.Email 
                                ?? emails?.FirstOrDefault()?.Email;
                    }
                }

                var token = GenerateJwtToken(email ?? userData?.Login ?? "unknown", userData?.Name ?? userData?.Login ?? "GitHub User", config);
                SetAuthCookie(context, token);
                
                logger.LogInformation("GitHub authentication successful for user: {User}", userData?.Login);
                return Results.Redirect("/Articles");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "GitHub authentication failed");
                return Results.BadRequest($"Auth failed: {ex.Message}");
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

    private static string GenerateJwtToken(string email, string name, IConfiguration config)
    {
        var jwtSecret = config["Authentication:Jwt:SecretKey"] ?? throw new InvalidOperationException("JWT SecretKey is not configured.");
        var key = Encoding.UTF8.GetBytes(jwtSecret);
        
        var claims = new[]
        {
            new Claim(ClaimTypes.Name, name),
            new Claim(ClaimTypes.Email, email),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddHours(1),
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }

    private static void SetAuthCookie(HttpContext context, string token)
    {
        context.Response.Cookies.Append("AuthToken", token, new CookieOptions
        {
            HttpOnly = true,
            Secure = false, // 開発環境ではfalse、本番環境ではtrueに
            SameSite = SameSiteMode.Lax,
            Expires = DateTimeOffset.UtcNow.AddHours(1)
        });
    }

    // PKCE Helpers
    private static string GenerateCodeVerifier()
    {
        var bytes = new byte[32];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(bytes);
        return Base64UrlEncode(bytes);
    }

    private static string GenerateCodeChallenge(string verifier)
    {
        using var sha256 = SHA256.Create();
        var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(verifier));
        return Base64UrlEncode(bytes);
    }

    private static string Base64UrlEncode(byte[] input)
    {
        return Convert.ToBase64String(input)
            .Replace("+", "-")
            .Replace("/", "_")
            .Replace("=", "");
    }
}
