using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace ReviewerAi.Api.Tests;

public class WebhookValidatorTests
{
    private const string Secret = "test-webhook-secret";

    private static WebhookValidator CreateValidator(string secret = Secret)
    {
        var options = Options.Create(new GitHubOptions { WebhookSecret = secret });
        return new WebhookValidator(options);
    }

    private static string ComputeSignature(string payload, string secret)
    {
        var key = Encoding.UTF8.GetBytes(secret);
        var bodyBytes = Encoding.UTF8.GetBytes(payload);
        var hash = HMACSHA256.HashData(key, bodyBytes);
        return "sha256=" + Convert.ToHexString(hash).ToLowerInvariant();
    }

    [Fact]
    public void ValidSignature_ReturnsTrue()
    {
        var validator = CreateValidator();
        var payload = "{\"action\":\"opened\"}";
        var signature = ComputeSignature(payload, Secret);

        Assert.True(validator.IsValidSignature(payload, signature));
    }

    [Fact]
    public void InvalidSignature_ReturnsFalse()
    {
        var validator = CreateValidator();
        var payload = "{\"action\":\"opened\"}";

        Assert.False(validator.IsValidSignature(payload, "sha256=invalid"));
    }

    [Fact]
    public void WrongPrefix_ReturnsFalse()
    {
        var validator = CreateValidator();

        Assert.False(validator.IsValidSignature("body", "sha1=abc123"));
    }

    [Fact]
    public void EmptySecret_ReturnsFalse()
    {
        var validator = CreateValidator(secret: "");

        Assert.False(validator.IsValidSignature("body", "sha256=abc"));
    }

    [Fact]
    public void DifferentPayload_ReturnsFalse()
    {
        var validator = CreateValidator();
        var signature = ComputeSignature("original", Secret);

        Assert.False(validator.IsValidSignature("tampered", signature));
    }
}
