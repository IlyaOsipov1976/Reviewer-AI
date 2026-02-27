using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace ReviewerAi.Api;

public class WebhookValidator(IOptions<GitHubOptions> options) : IWebhookValidator
{
    public bool IsValidSignature(string payload, string signatureHeader)
    {
        if (!signatureHeader.StartsWith("sha256=", StringComparison.OrdinalIgnoreCase))
            return false;

        var secret = options.Value.WebhookSecret;
        if (string.IsNullOrEmpty(secret))
            return false;

        var key = Encoding.UTF8.GetBytes(secret);
        var bodyBytes = Encoding.UTF8.GetBytes(payload);
        var hash = HMACSHA256.HashData(key, bodyBytes);
        var expectedHex = "sha256=" + Convert.ToHexString(hash).ToLowerInvariant();

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expectedHex),
            Encoding.UTF8.GetBytes(signatureHeader.ToLowerInvariant()));
    }
}
