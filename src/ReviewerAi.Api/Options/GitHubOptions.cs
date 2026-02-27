namespace ReviewerAi.Api;

public record GitHubOptions
{
    public string AppId { get; init; } = string.Empty;
    public string PrivateKeyPem { get; init; } = string.Empty;
    public string WebhookSecret { get; init; } = string.Empty;
    public string ClientId { get; init; } = string.Empty;
}
