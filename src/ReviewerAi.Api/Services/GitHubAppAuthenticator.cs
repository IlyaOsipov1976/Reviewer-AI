using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;

namespace ReviewerAi.Api;

public class GitHubAppAuthenticator(
    IOptions<GitHubOptions> options,
    ILogger<GitHubAppAuthenticator> logger,
    HttpClient httpClient) : IGitHubAppAuthenticator
{
    private readonly Dictionary<long, (string Token, DateTimeOffset Expiry)> _tokenCache = new();
    private readonly SemaphoreSlim _lock = new(1, 1);

    public string GenerateJwt()
    {
        var opt = options.Value;
        var pem = opt.PrivateKeyPem.Replace("\\n", "\n");

        using var rsa = RSA.Create();
        rsa.ImportFromPem(pem);

        var now = DateTimeOffset.UtcNow;
        var signingCredentials = new SigningCredentials(
            new RsaSecurityKey(rsa) { KeyId = opt.AppId },
            SecurityAlgorithms.RsaSha256)
        {
            CryptoProviderFactory = new CryptoProviderFactory { CacheSignatureProviders = false }
        };

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Issuer = opt.AppId,
            IssuedAt = now.AddSeconds(-30).UtcDateTime,
            Expires = now.AddMinutes(9).UtcDateTime,
            SigningCredentials = signingCredentials
        };

        var handler = new JwtSecurityTokenHandler();
        return handler.CreateEncodedJwt(tokenDescriptor);
    }

    public async Task<string> GetInstallationTokenAsync(long installationId, CancellationToken cancellationToken)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (_tokenCache.TryGetValue(installationId, out var cached)
                && cached.Expiry > DateTimeOffset.UtcNow.AddMinutes(5))
            {
                return cached.Token;
            }

            var jwt = GenerateJwt();
            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                $"https://api.github.com/app/installations/{installationId}/access_tokens");
            request.Headers.Add("Authorization", $"Bearer {jwt}");
            request.Headers.Add("Accept", "application/vnd.github+json");
            request.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
            request.Headers.Add("User-Agent", "ReviewerAi/1.0");

            var response = await httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadFromJsonAsync<InstallationTokenResponse>(cancellationToken: cancellationToken);
            var token = json!.Token;
            var expiry = json.ExpiresAt;

            _tokenCache[installationId] = (token, expiry);
            logger.LogInformation("Fetched installation token for {InstallationId}, expires {Expiry}.",
                installationId, expiry);
            return token;
        }
        finally
        {
            _lock.Release();
        }
    }

    private record InstallationTokenResponse(
        [property: JsonPropertyName("token")] string Token,
        [property: JsonPropertyName("expires_at")] DateTimeOffset ExpiresAt);
}
