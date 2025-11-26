# GitHub OAuth Setup Guide

## Overview

This application uses GitHub OAuth with PKCE (Proof Key for Code Exchange) for enhanced security. GitHub OAuth Apps require **both** a Client ID and Client Secret, even when using PKCE.

## Setup Instructions

### 1. Create a GitHub OAuth App

1. Go to [GitHub Settings → Developer settings → OAuth Apps](https://github.com/settings/developers)
2. Click **"New OAuth App"**
3. Fill in the application details:
   - **Application name**: `My RSS Reader` (or your preferred name)
   - **Homepage URL**: `http://localhost:8080`
   - **Authorization callback URL**: `http://localhost:8080/api/auth/github/callback`
4. Click **"Register application"**
5. You'll see your **Client ID** - copy this
6. Click **"Generate a new client secret"**
7. Copy the **Client Secret** immediately (you won't be able to see it again!)

### 2. Configure Environment Variables

Add your GitHub credentials to the `.env` file in the project root:

```env
# GitHub OAuth Configuration
Authentication__GitHub__ClientId=YOUR_GITHUB_CLIENT_ID
Authentication__GitHub__ClientSecret=YOUR_GITHUB_CLIENT_SECRET

# JWT Secret Key (generate a random string at least 32 characters long)
Authentication__Jwt__SecretKey=your-super-secret-jwt-key-at-least-32-chars-long
```

**Important Notes:**
- The Client Secret is **sensitive** - never commit it to version control
- The `.env` file is already in `.gitignore` to prevent accidental commits
- For production, use environment variables or a secure secrets manager

### 3. Generate a JWT Secret Key

You need a secure random string for JWT token signing. You can generate one using:

**PowerShell:**
```powershell
-join ((65..90) + (97..122) + (48..57) | Get-Random -Count 32 | % {[char]$_})
```

**Online:**
Visit https://generate-random.org/api-key-generator and generate a 32+ character key

### 4. Test the Configuration

1. Start the application:
   ```bash
   dotnet run
   ```

2. Navigate to `http://localhost:8080`

3. Click the GitHub login button

4. You should be redirected to GitHub to authorize the application

5. After authorization, you'll be redirected back to your application

## How PKCE Works with GitHub

GitHub OAuth Apps support PKCE as an **additional** security layer:

1. **Authorization Request**: App generates a `code_verifier` and sends a `code_challenge` to GitHub
2. **User Authorization**: User approves the application on GitHub
3. **Token Exchange**: App sends:
   - `client_id` (public)
   - `client_secret` (private)
   - `code` (from GitHub callback)
   - `code_verifier` (proves the original request came from this app)

The PKCE flow prevents authorization code interception attacks, even if the code is stolen.

## Troubleshooting

### Error: "incorrect_client_credentials"

This means either:
- Your Client ID is incorrect
- Your Client Secret is incorrect
- The credentials don't match the OAuth App

**Solution:** Double-check your `.env` file and ensure the values match your GitHub OAuth App settings.

### Error: "redirect_uri_mismatch"

The callback URL doesn't match what's configured in GitHub.

**Solution:** Ensure your GitHub OAuth App has the callback URL set to:
```
http://localhost:8080/api/auth/github/callback
```

### Error: "Missing code verifier"

The PKCE code verifier cookie was not found or expired.

**Solution:** 
- Clear your browser cookies
- Try the login flow again
- Ensure cookies are enabled in your browser

## Security Best Practices

1. **Never commit secrets**: The `.env` file is gitignored - keep it that way
2. **Use HTTPS in production**: GitHub OAuth requires HTTPS for production apps
3. **Rotate secrets regularly**: Generate new client secrets periodically
4. **Limit OAuth scopes**: Only request the permissions you need (currently: `user:email`)
5. **Validate tokens**: Always validate JWT tokens on the backend

## Production Deployment

For production environments:

1. **Update callback URL** in GitHub OAuth App settings to your production domain:
   ```
   https://yourdomain.com/api/auth/github/callback
   ```

2. **Set environment variables** in your hosting platform (Azure, AWS, etc.)

3. **Enable HTTPS**: Update cookie settings in `AuthEndpoints.cs`:
   ```csharp
   Secure = true,  // Change from false to true
   ```

4. **Use a secrets manager**: Store credentials in Azure Key Vault, AWS Secrets Manager, etc.

## API Endpoints

- `GET /api/auth/github/login` - Initiates GitHub OAuth flow
- `GET /api/auth/github/callback` - Handles GitHub callback and sets auth cookie
- `GET /api/auth/me` - Returns current user info (requires authentication)

## References

- [GitHub OAuth Apps Documentation](https://docs.github.com/en/apps/oauth-apps/building-oauth-apps/authorizing-oauth-apps)
- [PKCE RFC 7636](https://tools.ietf.org/html/rfc7636)
- [GitHub OAuth Troubleshooting](https://docs.github.com/apps/managing-oauth-apps/troubleshooting-oauth-app-access-token-request-errors)
